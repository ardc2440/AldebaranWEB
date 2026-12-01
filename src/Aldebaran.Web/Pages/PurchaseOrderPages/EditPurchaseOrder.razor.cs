using Aldebaran.Application.Services;
using Aldebaran.Application.Services.Notificator;
using Aldebaran.Web.Pages.PurchaseOrderPages.Components;
using Aldebaran.Web.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Radzen;
using Radzen.Blazor;
using ServiceModel = Aldebaran.Application.Services.Models;

namespace Aldebaran.Web.Pages.PurchaseOrderPages
{
    public partial class EditPurchaseOrder
    {
        #region Injections
        [Inject]
        protected ILogger<AddPurchaseOrder> Logger { get; set; }

        [Inject]
        protected NavigationManager NavigationManager { get; set; }

        [Inject]
        protected Microsoft.Extensions.Options.IOptions<Aldebaran.Web.Models.AppSettings> AppSettingsOptions { get; set; }

        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        protected SecurityService Security { get; set; }

        [Inject]
        protected TooltipService TooltipService { get; set; }

        [Inject]
        protected INotificationService NotificationService { get; set; }

        [Inject]
        protected ICustomerOrderService CustomerOrderService { get; set; }

        [Inject]
        protected IProviderService ProviderService { get; set; }

        [Inject]
        protected IEmployeeService EmployeeService { get; set; }

        [Inject]
        protected IDocumentTypeService DocumentTypeService { get; set; }

        [Inject]
        protected IStatusDocumentTypeService StatusDocumentTypeService { get; set; }

        [Inject]
        protected IPurchaseOrderService PurchaseOrderService { get; set; }

        [Inject]
        protected IProviderReferenceService ProviderReferenceService { get; set; }

        [Inject]
        protected IShipmentForwarderAgentMethodService ShipmentForwarderAgentMethodService { get; set; }

        [Inject]
        protected IPurchaseOrderDetailService PurchaseOrderDetailService { get; set; }

        [Inject]
        protected IPurchaseOrderNotificationService PurchaseOrderNotificationService { get; set; }

        [Inject]
        protected Aldebaran.Application.Services.Proformas.ITemporaryPurchaseOrderService TemporaryPurchaseOrderService { get; set; }

        [Inject]
        protected Aldebaran.Infraestructure.Common.Utils.ISharedStringLocalizer SharedLocalizer { get; set; }

        #endregion

        #region Parameters
        [Parameter]
        public string PURCHASE_ORDER_ID { get; set; } = null;
        #endregion

        #region Variables
        protected bool IsErrorVisible;
        protected ServiceModel.PurchaseOrder PurchaseOrder;
        protected IEnumerable<ServiceModel.Provider> Providers;
        protected IEnumerable<ServiceModel.ShipmentForwarderAgentMethod> ShipmentForwarderAgentMethods;
        protected RadzenDropDownDataGrid<int> ProviderDropDownDataGrid;

        protected ICollection<ServiceModel.PurchaseOrderDetail> PurchaseOrderDetails = new List<ServiceModel.PurchaseOrderDetail>();
        protected RadzenDataGrid<ServiceModel.PurchaseOrderDetail> PurchaseOrderDetailGrid;
        private bool Submitted = false;
        protected bool IsSubmitInProgress;
        protected bool isLoadingInProgress;
        protected string Error;
        protected int lastReferenceId = 0;
        protected short lastWarehouseId = 0;

        protected int count = 0;
        #endregion

        #region Overrides
        protected override async Task OnInitializedAsync()
        {
            try
            {
                isLoadingInProgress = true;
                if (PURCHASE_ORDER_ID == null)
                    NavigationManager.NavigateTo("purchase-orders");
                var valid = int.TryParse(PURCHASE_ORDER_ID, out var purchaseOrderId);
                if (!valid)
                    NavigationManager.NavigateTo("purchase-orders");

                // RQM OC desde proformas (T19): la OC creada desde una proforma solo la modifica el perfil especial.
                if (!await TemporaryPurchaseOrderService.CanModifyPurchaseOrderAsync(purchaseOrderId,
                        Security.IsInRole("Administrador", Aldebaran.Application.Services.Proformas.ProformaRoles.ModifyFromProforma)))
                {
                    NavigationManager.NavigateTo("unauthorized");
                    return;
                }
                PurchaseOrder = await PurchaseOrderService.FindAsync(purchaseOrderId);
                RequirePositiveUnitCost = Aldebaran.Application.Services.PurchaseOrderCostRules.RequiresPositiveUnitCost(
                    AppSettingsOptions.Value.RequireUnitCostOnManualPurchaseOrderUpdate, await TemporaryPurchaseOrderService.IsPurchaseOrderFromProformaAsync(purchaseOrderId),
                    PurchaseOrder.CreationDate, AppSettingsOptions.Value.ZeroUnitCostAllowedBeforeDate);
                PurchaseOrder.ProformaNumber = PurchaseOrder.ProformaNumber.Trim();
                if (PurchaseOrder == null)
                    NavigationManager.NavigateTo("purchase-orders");
                var orderDetails = await PurchaseOrderDetailService.GetByPurchaseOrderIdAsync(purchaseOrderId);
                PurchaseOrderDetails = orderDetails.ToList();

                await LoadData(new LoadDataArgs { Filter = PurchaseOrder.Provider.ProviderName, Skip = 0, Top = 1 });

                PROVIDER_ID = PurchaseOrder.ProviderId;
            }
            finally
            {
                isLoadingInProgress = false;
            }

        }
        #endregion

        #region Events
        protected async Task LoadData(LoadDataArgs args)
        {
            await Task.Yield();

            var (providers, _count) = string.IsNullOrEmpty(args.Filter) ? await ProviderService.GetAsync(args.Skip.Value, args.Top.Value) : await ProviderService.GetAsync(args.Skip.Value, args.Top.Value, args.Filter);
            Providers = providers.ToList();
            count = _count;
        }
        void ShowTooltip(ElementReference elementReference, string content, TooltipOptions options = null) => TooltipService.Open(elementReference, content, options);
        private async Task ShowImageDialog(string articleName) => DialogService.Open<ImageDialog>("", new Dictionary<string, object>
            {
                { "ArticleName", articleName }
            });
        #endregion

        #region PurchaseOrder
        private int PROVIDER_ID { get; set; }
        protected async Task FormSubmit()
        {
            // ✅ Protección contra doble submit (sin bloquear validación inline)
            if (IsSubmitInProgress) return;
            
            try
            {
                IsSubmitInProgress = true;
                Submitted = true;
                
                if (!PurchaseOrderDetails.Any())
                {
                    // ✅ Mantener Submitted = true para mostrar validación inline
                    // ✅ NO activar IsErrorVisible para evitar RadzenAlert superior
                    return;
                }

                if (!Aldebaran.Application.Services.PurchaseOrderCostRules.AllLinesHaveValidUnitCost(PurchaseOrderDetails.Select(d => d.UnitCost), RequirePositiveUnitCost))
                {
                    IsErrorVisible = true;
                    Error = RequirePositiveUnitCost ? "Todas las referencias deben tener un costo unitario mayor a cero" : "El costo unitario no puede ser negativo";
                    Submitted = false;
                    return;
                }

                var purchaseOrderDetails = PurchaseOrderDetails.Select(s => new ServiceModel.PurchaseOrderDetail
                {
                    ReferenceId = s.ReferenceId,
                    WarehouseId = s.WarehouseId,
                    RequestedQuantity = s.RequestedQuantity,
                    UnitCost = s.UnitCost,
                    PurchaseOrderDetailId = s.PurchaseOrderDetailId
                }).ToList();
                var ordersAffected = await PurchaseOrderService.GetAffectedCustomerOrders(PurchaseOrder.PurchaseOrderId, PurchaseOrder.ExpectedReceiptDate, purchaseOrderDetails);
                var reasonResult = await DialogService.OpenAsync<PurchaseOrderModificationReasonDialog>("Confirmar modificación", new Dictionary<string, object> { { "DOCUMENT_TYPE_CODE", "O" }, { "TITLE", "Está seguro que desea actualizar esta orden de compra?" }, { "CUSTOMER_ORDERS", ordersAffected } }, options: new DialogOptions { CloseDialogOnOverlayClick = false, Width = "800px" });
                if (reasonResult == null)
                {
                    Submitted = false; // ✅ Resetear antes del return
                    return;
                }

                var reason = (ServiceModel.Reason)reasonResult;
                var now = DateTime.Now;
                // Complementar la orden compra
                PurchaseOrder.PurchaseOrderDetails = purchaseOrderDetails;

                var modifiedPurchaseOrderId = await PurchaseOrderService.UpdateAsync(PurchaseOrder.PurchaseOrderId, PurchaseOrder, reason, ordersAffected);
                await PurchaseOrderNotificationService.NotifyToCustomers(modifiedPurchaseOrderId, NavigationManager.BaseUri);

                NavigationManager.NavigateTo($"purchase-orders/edit/{PurchaseOrder.PurchaseOrderId}");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(FormSubmit));
                IsErrorVisible = true;
                Error = ex.Message;
                Submitted = false; // ✅ Resetear en caso de error para permitir reintento
            }
            finally
            {
                IsSubmitInProgress = false;
            }
        }

        //protected async Task NotifyToCustomers(int modifiedPurchaseOrderId, CancellationToken ct = default)
        //{
        //    var NotificationTemplateName = "PurchaseOrder:Update:Customer:Order";
        //    var purchaseOrderNotifications = await PurchaseOrderNotificationService.GetByModifiedPurchaseOrder(modifiedPurchaseOrderId, ct);
        //    foreach (var pon in purchaseOrderNotifications)
        //    {
        //        string[] emails = pon.NotifiedMailList.Split(";");
        //        var uid = Guid.NewGuid().ToString();
        //        var message = new MessageModel
        //        {
        //            HookUrl = new Uri($"{NavigationManager.BaseUri.TrimEnd('/')}/Notification/PurchaseOrderUpdate"),
        //            Header = new MessageModel.EnvelopeHeader
        //            {
        //                MessageUid = uid,
        //                ReceiverUrn = emails.Where(s => s != null).ToArray(),
        //                Subject = "Sales",
        //            },
        //            Body = new MessageModel.EnvelopeBody
        //            {
        //                Template = NotificationTemplateName,
        //            }
        //        };
        //        var additionalBodyMessage = $"<p>Datos del pedido afectado: <br /><br />" +
        //                                    $"Pedido No.: {pon.CustomerOrder.OrderNumber}<br />" +
        //                                    $"Fecha de pedido: {pon.CustomerOrder.OrderDate.ToString(SharedLocalizer["date:format"])}<br />" +
        //                                    $"Fecha estimada de entrega: {pon.CustomerOrder.EstimatedDeliveryDate.ToString(SharedLocalizer["date:format"])}</p>";
        //        await PurchaseOrderNotificationService.UpdateAsync(pon.PurchaseOrderNotificationId, uid, ServiceModel.NotificationStatus.InProcess, ct);
        //        await NotificationService.Send(message, additionalBodyMessage, ct);
        //    }
        //}

        protected async Task AgentForwarderHandler(ServiceModel.ForwarderAgent agent)
        {
            PurchaseOrder.ForwarderAgentId = agent?.ForwarderAgentId ?? 0;
            if (PurchaseOrder.ForwarderAgentId == 0)
            {
                ShipmentForwarderAgentMethods = new List<ServiceModel.ShipmentForwarderAgentMethod>();
                return;
            }
            ShipmentForwarderAgentMethods = await ShipmentForwarderAgentMethodService.GetByForwarderAgentIdAsync(PurchaseOrder.ForwarderAgentId.Value);
        }
        protected async Task CancelPurchaseOrder(MouseEventArgs args)
        {
            NavigationManager.NavigateTo("purchase-orders");
        }

        protected async Task ProviderSelectionChange(object providerId)
        {
            int id = (int)providerId;
            if (!PurchaseOrderDetails.Any())
            {
                PROVIDER_ID = id;
                return;
            }

            if (await DialogService.Confirm("Al realizar cambio de proveedor, las referencias agregadas serán borradas, esta seguro que desea cambiar de proveedor?", options: new ConfirmOptions { OkButtonText = "Si", CancelButtonText = "No" }, title: "Confirmar eliminación") == true)
            {
                PurchaseOrderDetails = new List<ServiceModel.PurchaseOrderDetail>();
                PROVIDER_ID = id;
                return;
            }

            PurchaseOrder.ProviderId = PROVIDER_ID;

            var p = Providers.First(p => p.ProviderId == PROVIDER_ID);
            await ProviderDropDownDataGrid.DataGrid.SelectRow(p, false);
        }

        #endregion

        #region PurchaseOrderDetail

        protected async Task<string> GetReferenceHint(ServiceModel.ItemReference reference) => $"({reference.Item.Line.LineName}) {reference.Item.ItemName} - {reference.ReferenceName}";

        /// <summary>Costo unitario mayor a cero obligatorio (siempre en OC de proforma; en OC manual según AppSettings).</summary>
        protected bool RequirePositiveUnitCost = true;

        protected async Task AddPurchaseOrderDetail(MouseEventArgs args)
        {
            if (PurchaseOrder.ProviderId == 0)
                return;
            
            // ✅ Limpiar validación inline cuando el usuario agrega detalles
            Submitted = false;
            
            var providerReferences = await ProviderReferenceService.GetByProviderIdAsync(PurchaseOrder.ProviderId);
            var itemReferences = providerReferences.Where(w => w.ItemReference.IsActive && w.ItemReference.Item.IsActive && w.ItemReference.Item.Line.IsActive).Select(s => s.ItemReference).ToList();
            var result = await DialogService.OpenAsync<AddPurchaseOrderDetail>("Nueva referencia",
                new Dictionary<string, object> {
                    { "ProviderItemReferences", itemReferences.ToList() },
                    { "PurchaseOrderDetails", PurchaseOrderDetails.ToList() },
                    { "LastReferenceId", lastReferenceId },
                    { "LastWarehouseId", lastWarehouseId},
                    { "ProviderId", PurchaseOrder.ProviderId},
                    { "PurchaseOrderId", PurchaseOrder.PurchaseOrderId},
                    { "RequirePositiveUnitCost", RequirePositiveUnitCost }
                });
            if (result == null)
                return;
            var detail = (ServiceModel.PurchaseOrderDetail)result;
            PurchaseOrderDetails.Add(detail);
            lastReferenceId = detail.ReferenceId;
            lastWarehouseId = detail.WarehouseId;
            await PurchaseOrderDetailGrid.Reload();
        }
        protected async Task DeletePurchaseOrderDetail(ServiceModel.PurchaseOrderDetail item)
        {
            if (await DialogService.Confirm("Está seguro que desea eliminar esta referencia?", options: new ConfirmOptions { OkButtonText = "Si", CancelButtonText = "No" }, title: "Confirmar eliminación") == true)
            {
                PurchaseOrderDetails.Remove(item);
                await PurchaseOrderDetailGrid.Reload();
            }
        }
        protected async Task EditPurchaseOrderDetail(ServiceModel.PurchaseOrderDetail item)
        {
            var providerReferences = await ProviderReferenceService.GetByProviderIdAsync(PurchaseOrder.ProviderId);
            var itemReferences = providerReferences.Select(s => s.ItemReference).ToList();
            var result = await DialogService.OpenAsync<EditPurchaseOrderDetail>("Actualizar referencia",
                new Dictionary<string, object> {
                    { "PurchaseOrderDetail", item },
                    { "PurchaseOrderDetails", PurchaseOrderDetails.ToList() },
                    { "ProviderId", PurchaseOrder.ProviderId},
                    { "PurchaseOrderId", PurchaseOrder.PurchaseOrderId},
                    { "RequirePositiveUnitCost", RequirePositiveUnitCost }
                });
            if (result == null)
                return;
            await PurchaseOrderDetailGrid.Reload();
        }
        #endregion

        
    }
}