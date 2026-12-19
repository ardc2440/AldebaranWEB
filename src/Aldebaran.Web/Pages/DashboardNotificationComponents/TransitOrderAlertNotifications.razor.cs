using Aldebaran.Application.Services;
using Aldebaran.Application.Services.TransitOrderAlerts;
using Aldebaran.Web.Resources.LocalizedControls;
using Aldebaran.Web.Utils;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace Aldebaran.Web.Pages.DashboardNotificationComponents
{
    /// <summary>RQM Alerta de OC en tránsito por pedidos anulados: pestaña del Tablero.</summary>
    public partial class TransitOrderAlertNotifications
    {
        /// <summary>Identificador de la pestaña en Index (UpdateAlert / AlertClick).</summary>
        public const int AlertId = 14;

        [Inject] protected SecurityService Security { get; set; }
        [Inject] protected NotificationService NotificationService { get; set; }
        [Inject] protected TooltipService TooltipService { get; set; }
        [Inject] protected DialogService DialogService { get; set; }
        [Inject] public IDashBoardService DashBoardService { get; set; }
        [Inject] public ITransitOrderAlertService TransitOrderAlertService { get; set; }
        [Inject] public ITimerPreferenceService TimerPreferenceService { get; set; }
        [Inject] protected ILogger<TransitOrderAlertNotifications> Logger { get; set; }

        [Parameter] public EventCallback<(int, bool)> OnAlertVisibleChanged { get; set; }

        readonly GridTimer GridTimer = new GridTimer("TransitOrderAlerts-GridTimer");
        List<DataTimer> Timers;
        protected int? employeeId;
        protected string search = "";
        protected IReadOnlyList<TransitOrderAlertView> alerts = Array.Empty<TransitOrderAlertView>();
        protected IList<TransitOrderAlertView> selected = new List<TransitOrderAlertView>();
        protected LocalizedDataGrid<TransitOrderAlertView> grid;
        private HashSet<int> knownIds = new();

        protected override async Task OnInitializedAsync()
        {
            Timers = TimerPreferenceService.Timers;
            employeeId = (await DashBoardService.FindByLoginUserIdAsync(Security.User.Id))?.EmployeeId;
            await GridTimer.InitializeTimer(TimerPreferenceService.GetTimerPreferences(GridTimer.Key), async (sender, e) => await InvokeAsync(GridData_Update));
            await GridData_Update();
        }

        public Task Update() => GridData_Update();

        protected async Task GridData_Update()
        {
            if (employeeId == null)
                return;
            try
            {
                GridTimer.IsLoading = true;
                GridTimer.LastUpdate = DateTime.Now;
                alerts = await TransitOrderAlertService.GetPendingForEmployeeAsync(employeeId.Value, Security.IsInRole("Administrador"), search);
                // Como en las demás vistas del Tablero, refrescar o buscar limpia la selección.
                selected = new List<TransitOrderAlertView>();
                var ids = alerts.Select(a => a.TransitOrderAlertId).ToHashSet();
                // Aviso (gif) cuando aparecen alertas nuevas desde la última consulta.
                if (ids.Except(knownIds).Any())
                    await OnAlertVisibleChanged.InvokeAsync((AlertId, true));
                knownIds = ids;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "No se pudieron consultar las alertas de OC en tránsito");
                NotificationService.Notify(NotificationSeverity.Error, "Actualización de información", "No se ha podido actualizar la información, favor intente manualmente.");
            }
            finally
            {
                GridTimer.IsLoading = false;
                StateHasChanged();
            }
        }

        protected async Task Search(ChangeEventArgs args)
        {
            search = $"{args.Value}";
            await grid.GoToPage(0);
            await GridData_Update();
        }

        /// <summary>Alertas de la página visible, en el orden que muestra la grilla.</summary>
        protected IReadOnlyList<TransitOrderAlertView> VisibleAlerts => grid?.PagedView?.ToList() ?? new List<TransitOrderAlertView>();

        protected async Task ShowTooltip(ElementReference element, string content)
        {
            TooltipService.Open(element, content, new TooltipOptions { Position = TooltipPosition.Left });
            await Task.Delay(1000);
            TooltipService.Close();
        }

        protected async Task HideAsync(IReadOnlyCollection<int> ids)
        {
            if (ids.Count == 0 || employeeId == null)
                return;
            if (await DialogService.Confirm("Desea ocultar las alarmas seleccionadas?. No volverán a salir en su Home", "Ocultar alarmas", new ConfirmOptions { OkButtonText = "Si", CancelButtonText = "No" }) != true)
                return;
            await TransitOrderAlertService.HideAsync(ids, employeeId.Value);
            selected = new List<TransitOrderAlertView>();
            await GridData_Update();
        }

        protected async Task OrderDetailAsync(int customerOrderId) =>
            await DialogService.OpenAsync<CustomerOrderPages.CustomerOrderDetails>("Detalles del pedido", new Dictionary<string, object> { { "CustomerOrderId", customerOrderId } },
                new DialogOptions { CloseDialogOnOverlayClick = false, Width = "800px" });
    }
}
