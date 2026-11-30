using Aldebaran.Application.Services;
using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Aldebaran.Web.Resources.LocalizedControls;
using Microsoft.AspNetCore.Components;
using Radzen;
using ServiceModel = Aldebaran.Application.Services.Models;

namespace Aldebaran.Web.Pages.ProformaPages
{
    /// <summary>Revisión lado a lado de una OC temporal: documento y "como se leyó" a la izquierda, líneas a la derecha.</summary>
    public partial class ProformaReviewPage : ComponentBase
    {
        #region Injections
        [Inject] protected ILogger<ProformaReviewPage> Logger { get; set; }
        [Inject] protected NavigationManager NavigationManager { get; set; }
        [Inject] protected DialogService DialogService { get; set; }
        [Inject] protected NotificationService NotificationService { get; set; }
        [Inject] protected IProformaReviewService ReviewService { get; set; }
        [Inject] protected IProviderService ProviderService { get; set; }
        [Inject] protected IShipmentForwarderAgentMethodService ShipmentForwarderAgentMethodService { get; set; }
        [Inject] protected IProformaApprovalService ApprovalService { get; set; }
        [Inject] protected IEmployeeService EmployeeService { get; set; }
        [Inject] protected SecurityService Security { get; set; }
        [Inject] protected IPurchaseOrderService PurchaseOrderService { get; set; }
        [Inject] protected IPurchaseOrderNotificationService PurchaseOrderNotificationService { get; set; }
        #endregion

        [Parameter] public int TEMPORARY_PURCHASE_ORDER_ID { get; set; }

        #region Variables
        protected ProformaReview Review;
        protected ProformaReviewHeader Header = new();
        protected IEnumerable<ServiceModel.Provider> Providers = Array.Empty<ServiceModel.Provider>();
        protected IEnumerable<ServiceModel.ShipmentForwarderAgentMethod> ShipmentMethods = Array.Empty<ServiceModel.ShipmentForwarderAgentMethod>();
        protected LocalizedDataGrid<ProformaReviewLine> LinesGrid;
        protected IList<ProformaReviewLine> SelectedLines = new List<ProformaReviewLine>();
        protected int DocumentTab;
        protected IReadOnlyList<string> Problems;
        protected IReadOnlyList<ProformaVariationView> Variations = Array.Empty<ProformaVariationView>();
        protected IReadOnlyList<ProformaVersionView> Versions = Array.Empty<ProformaVersionView>();
        protected IReadOnlyList<Aldebaran.Application.Services.Models.TrackLogs.TrackEntry> History = Array.Empty<Aldebaran.Application.Services.Models.TrackLogs.TrackEntry>();
        protected bool IsLoading = true;
        protected bool IsSaving;
        protected bool IsErrorVisible;
        protected string Error;
        #endregion

        protected bool CanApprove => Security.IsInRole("Administrador", "Aprobar órdenes de compra temporales");

        /// <summary>Vista previa HTML de Word y Excel (el navegador no los muestra); PDF e imágenes se ven directamente.</summary>
        protected string PreviewHtml;
        protected bool PreviewLoading;

        /// <summary>La vista previa se arma después de mostrar la página: un Excel grande no retrasa la revisión.</summary>
        private async Task LoadPreviewAsync(string fileName)
        {
            PreviewLoading = true;
            try
            {
                var html = await ReviewService.GetPreviewHtmlAsync(fileName);
                await InvokeAsync(() => { PreviewHtml = html; PreviewLoading = false; StateHasChanged(); });
            }
            catch (Exception)
            {
                await InvokeAsync(() => { PreviewLoading = false; StateHasChanged(); });
            }
        }

        protected string FileUrl => $"proforma-files/{Uri.EscapeDataString(Review.FileName)}";

        protected decimal CalculatedTotal => ProformaReviewRules.TotalValue(
            Review.Lines.Select(l => (((char)l.Status).ToString(), l.Quantity, l.UnitCost)), Header.AdditionalCost);

        protected string StatusSummary => string.Join(" · ", Review.Lines.GroupBy(l => l.Status).OrderBy(g => g.Key)
            .Select(g => $"{g.Count()} {ProformaLineStatusText.Label(g.Key).ToLowerInvariant()}"));

        protected override async Task OnInitializedAsync()
        {
            try
            {
                Review = await ReviewService.GetAsync(TEMPORARY_PURCHASE_ORDER_ID);
                if (Review == null)
                {
                    ShowError("La orden de compra temporal no existe.");
                    return;
                }
                Header = Copy(Review.Header);
                if (Review.IsAdjustment)
                    Variations = await ApprovalService.GetVariationsAsync(Review.TemporaryPurchaseOrderId);
                var (providers, _) = await ProviderService.GetAsync();
                Providers = providers.OrderBy(p => p.ProviderName).ToList();
                await LoadShipmentMethodsAsync();
                if (!Review.IsPdf && !Review.IsImage)
                    _ = LoadPreviewAsync(Review.FileName);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(OnInitializedAsync));
                ShowError("No se pudo abrir la proforma.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        protected async Task AgentForwarderHandler(ServiceModel.ForwarderAgent agent)
        {
            // El selector también avisa al cargar el agente vigente: solo se limpia el método si el agente cambió.
            if (Header.ForwarderAgentId != agent?.ForwarderAgentId)
            {
                Header.ForwarderAgentId = agent?.ForwarderAgentId;
                Header.ShipmentForwarderAgentMethodId = null;
            }
            await LoadShipmentMethodsAsync();
        }

        private async Task LoadShipmentMethodsAsync() =>
            ShipmentMethods = Header.ForwarderAgentId is > 0
                ? (await ShipmentForwarderAgentMethodService.GetByForwarderAgentIdAsync(Header.ForwarderAgentId.Value)).ToList()
                : Array.Empty<ServiceModel.ShipmentForwarderAgentMethod>();

        /// <summary>Agente elegido sin métodos de envío configurados: la lista queda vacía y no se puede aprobar; se le explica al usuario.</summary>
        protected bool AgentWithoutShipmentMethods => Header.ForwarderAgentId is > 0 && !ShipmentMethods.Any();

        protected async Task SaveHeaderAsync()
        {
            await RunAsync(async () =>
            {
                await ReviewService.UpdateHeaderAsync(Review.TemporaryPurchaseOrderId, Header);
                await ReloadAsync();
                Notify("Encabezado guardado.");
            });
        }

        protected async Task VerifyAsync()
        {
            await RunAsync(async () =>
            {
                await SavePendingHeaderAsync();
                Problems = await ApprovalService.VerifyAsync(Review.TemporaryPurchaseOrderId);
                await ReloadAsync();
            });
        }

        /// <summary>
        /// Verificar, Aprobar y Aplicar ajuste validan lo guardado en la OC temporal. Lo que el usuario cambió en el encabezado
        /// (transportadora, método de envío, fechas...) se guarda antes; si no, la verificación no lo ve y la recarga lo borra de la pantalla.
        /// </summary>
        private async Task SavePendingHeaderAsync()
        {
            if (Review.IsEditable)
                await ReviewService.UpdateHeaderAsync(Review.TemporaryPurchaseOrderId, Header);
        }

        protected async Task ApproveAsync()
        {
            if (await DialogService.Confirm("Se creará la orden de compra con las líneas identificadas, igual a esta orden temporal. ¿Continuar?", "Aprobar",
                    new ConfirmOptions { OkButtonText = "Aprobar", CancelButtonText = "Cancelar" }) != true)
                return;
            await RunAsync(async () =>
            {
                await SavePendingHeaderAsync();
                var problems = await ApprovalService.VerifyAsync(Review.TemporaryPurchaseOrderId);
                if (problems.Count > 0)
                {
                    Problems = problems;
                    await ReloadAsync();
                    return;
                }
                var employee = await EmployeeService.FindByLoginUserIdAsync(Security.User.Id) ?? throw new ArgumentException("El usuario no tiene un empleado asociado.");
                var purchaseOrderId = await ApprovalService.ApproveAsync(Review.TemporaryPurchaseOrderId, employee.EmployeeId);
                Problems = null;
                await ReloadAsync();
                Notify($"Se creó la orden de compra {Review.PurchaseOrderNumber}.");
            });
        }

        protected async Task ApplyAdjustmentAsync()
        {
            await RunAsync(async () =>
            {
                await SavePendingHeaderAsync();
                var problems = await ApprovalService.VerifyAsync(Review.TemporaryPurchaseOrderId);
                if (problems.Count > 0)
                {
                    Problems = problems;
                    await ReloadAsync();
                    return;
                }
                var plan = await ApprovalService.PrepareAdjustmentAsync(Review.TemporaryPurchaseOrderId);
                var po = plan.PurchaseOrder;
                var ordersAffected = await PurchaseOrderService.GetAffectedCustomerOrders(po.PurchaseOrderId, po.ExpectedReceiptDate, po.PurchaseOrderDetails);
                var reasonResult = await DialogService.OpenAsync<Aldebaran.Web.Pages.PurchaseOrderPages.Components.PurchaseOrderModificationReasonDialog>("Confirmar ajuste de la orden de compra",
                    new Dictionary<string, object> { { "DOCUMENT_TYPE_CODE", "O" }, { "TITLE", $"¿Aplicar a la orden de compra {po.OrderNumber} las {ProformaAdjustmentComparer.Changes(plan.Variations).Count} variaciones de la proforma?" }, { "CUSTOMER_ORDERS", ordersAffected } },
                    new DialogOptions { CloseDialogOnOverlayClick = false, Width = "800px" });
                if (reasonResult is not Aldebaran.Application.Services.Models.Reason reason)
                    return;
                var employee = await EmployeeService.FindByLoginUserIdAsync(Security.User.Id) ?? throw new ArgumentException("El usuario no tiene un empleado asociado.");
                var modifiedId = await ApprovalService.ApplyAdjustmentAsync(Review.TemporaryPurchaseOrderId, plan, reason, ordersAffected, employee.EmployeeId);
                await PurchaseOrderNotificationService.NotifyToCustomers(modifiedId, NavigationManager.BaseUri);
                Problems = null;
                await ReloadAsync();
                Notify($"Ajuste aplicado a la orden de compra {po.OrderNumber}.");
            });
        }

        protected async Task RemoveReferenceAsync(int referenceId) =>
            await RunAsync(async () =>
            {
                await ReviewService.RemovePurchaseOrderReferenceAsync(Review.TemporaryPurchaseOrderId, referenceId);
                await ReloadAsync(keepHeaderEdits: true);
            });

        protected async Task KeepReferenceAsync(int referenceId) =>
            await RunAsync(async () =>
            {
                await ReviewService.KeepPurchaseOrderReferenceAsync(Review.TemporaryPurchaseOrderId, referenceId);
                await ReloadAsync(keepHeaderEdits: true);
            });

        protected async Task LoadVersionsAsync() =>
            await RunAsync(async () => Versions = await ApprovalService.GetVersionsAsync(Review.LinkedPurchaseOrderId!.Value));

        protected async Task DiscardAsync()
        {
            var reason = await DialogService.OpenAsync<ProformaDiscardDialog>("Descartar la orden de compra temporal", null, new DialogOptions { Width = "520px" }) as string;
            if (string.IsNullOrWhiteSpace(reason))
                return;
            await RunAsync(async () =>
            {
                var employee = await EmployeeService.FindByLoginUserIdAsync(Security.User.Id) ?? throw new ArgumentException("El usuario no tiene un empleado asociado.");
                await ApprovalService.DiscardAsync(Review.TemporaryPurchaseOrderId, employee.EmployeeId, reason);
                Problems = null;
                await ReloadAsync();
                Notify("Orden de compra temporal descartada.");
            });
        }

        protected async Task LoadHistoryAsync() =>
            await RunAsync(async () => History = await ReviewService.GetHistoryAsync(Review.TemporaryPurchaseOrderId));

        protected async Task ShowTrackAsync(Aldebaran.Application.Services.Models.TrackLogs.TrackEntry entry) =>
            await DialogService.OpenAsync<Aldebaran.Web.Pages.LogPages.TrackDetailDialog>($"{entry.EntityDisplayName} - {entry.ModifiedDate:dd/MM/yyyy HH:mm:ss}",
                new Dictionary<string, object> { { "Entry", entry } }, new DialogOptions { Width = "900px", Resizable = true });

        protected async Task EditLineAsync(ProformaReviewLine line)
        {
            SelectLine(line);
            var saved = await DialogService.OpenAsync<ProformaLineDialog>($"Línea L{line.LineNumber}", new Dictionary<string, object>
            {
                { nameof(ProformaLineDialog.TemporaryPurchaseOrderId), Review.TemporaryPurchaseOrderId },
                { nameof(ProformaLineDialog.ProviderId), Header.ProviderId },
                { nameof(ProformaLineDialog.Line), line }
            }, new DialogOptions { Width = "760px" });
            if (saved is true)
                await ReloadAsync(line.DetailId, keepHeaderEdits: true);
        }

        protected async Task AddLineAsync()
        {
            var saved = await DialogService.OpenAsync<ProformaLineDialog>("Agregar línea", new Dictionary<string, object>
            {
                { nameof(ProformaLineDialog.TemporaryPurchaseOrderId), Review.TemporaryPurchaseOrderId },
                { nameof(ProformaLineDialog.ProviderId), Header.ProviderId }
            }, new DialogOptions { Width = "760px" });
            if (saved is true)
                await ReloadAsync(keepHeaderEdits: true);
        }

        /// <summary>
        /// Línea creada con "Eliminar de la OC" (ajuste de una OC manual): no viene de la proforma y solo se deshace con
        /// "Mantener en la OC"; editarla la convertiría en una línea de la proforma.
        /// </summary>
        protected bool IsPurchaseOrderRemoval(ProformaReviewLine line) =>
            line.IsAddedByUser && line.Status == ProformaLineStatus.Excluded && line.SourceRows.Count == 0
            && Variations.Any(v => v.CanKeep && v.ReferenceId == line.ReferenceId);

        protected void SelectLine(ProformaReviewLine line)
        {
            SelectedLines = line == null ? new List<ProformaReviewLine>() : new List<ProformaReviewLine> { line };
        }

        protected ProformaReviewLine LineOfRow(int row) => Review.Lines.FirstOrDefault(l => l.SourceRows.Contains(row));

        protected string RowClass(int row, ProformaReviewLine line)
        {
            if (line == null)
                return "proforma-read-unused";
            var selected = SelectedLines.FirstOrDefault();
            var status = $"proforma-read-{char.ToLowerInvariant((char)line.Status)}";
            return selected != null && selected.SourceRows.Contains(row) ? $"{status} proforma-read-selected" : status;
        }

        protected void LineRowRender(RowRenderEventArgs<ProformaReviewLine> args)
        {
            if (args.Data.Status == ProformaLineStatus.Excluded)
                args.Attributes.Add("style", "opacity: 0.55");
        }

        /// <param name="keepHeaderEdits">
        /// true al recargar por cambios en las líneas: conserva lo que el usuario lleva digitado en el encabezado y aún no guardó
        /// (si no, la recarga lo borraría de la pantalla).
        /// </param>
        private async Task ReloadAsync(int? selectDetailId = null, bool keepHeaderEdits = false)
        {
            Review = await ReviewService.GetAsync(Review.TemporaryPurchaseOrderId);
            Variations = Review.IsAdjustment ? await ApprovalService.GetVariationsAsync(Review.TemporaryPurchaseOrderId) : Array.Empty<ProformaVariationView>();
            if (!keepHeaderEdits)
                Header = Copy(Review.Header);
            SelectLine(Review.Lines.FirstOrDefault(l => l.DetailId == selectDetailId));
        }

        private async Task RunAsync(Func<Task> action)
        {
            try
            {
                IsSaving = true;
                IsErrorVisible = false;
                await action();
            }
            catch (ArgumentException ex)
            {
                ShowError(ex.Message);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(RunAsync));
                ShowError("No se pudo guardar. Intente de nuevo o contacte al administrador.");
            }
            finally
            {
                IsSaving = false;
            }
        }

        private static ProformaReviewHeader Copy(ProformaReviewHeader h) => new()
        {
            ProviderId = h.ProviderId, ProformaNumber = h.ProformaNumber, ProformaDate = h.ProformaDate, RequestDate = h.RequestDate,
            ExpectedReceiptDate = h.ExpectedReceiptDate, ForwarderAgentId = h.ForwarderAgentId, ShipmentForwarderAgentMethodId = h.ShipmentForwarderAgentMethodId,
            ImportNumber = h.ImportNumber, EmbarkationPort = h.EmbarkationPort, AdditionalCost = h.AdditionalCost, DifferenceAccepted = h.DifferenceAccepted
        };

        private void Notify(string detail) =>
            NotificationService.Notify(new NotificationMessage { Severity = NotificationSeverity.Success, Summary = "Revisar proforma", Detail = detail });

        private void ShowError(string message)
        {
            Error = message;
            IsErrorVisible = true;
        }
    }
}
