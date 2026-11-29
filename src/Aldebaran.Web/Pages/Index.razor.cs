using Aldebaran.Application.Services;
using Aldebaran.Application.Services.Models;
using Aldebaran.Web.Pages.DashboardNotificationComponents;  
using Aldebaran.Web.Utils;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Caching.Memory;
using Radzen;

namespace Aldebaran.Web.Pages
{
    public partial class Index : IDisposable
    {
        #region Injections
        [Inject]
        protected ILogger<Index> Logger { get; set; }

        [Inject]
        protected NotificationService NotificationService { get; set; }

        [Inject]
        public IDashBoardService DashBoardService { get; set; }

        [Inject]
        public ITimerPreferenceService TimerPreferenceService { get; set; }

        [Inject]
        protected SecurityService Security { get; set; }
        #endregion
                
        /// <summary>Prefijo de las notificaciones de escritorio de la alerta (notification_definitions.NAME, script 13: una por acción) y valor de ?alerta= que abre su pestaña.</summary>
        public const string TransitOrderAlertNotificationPrefix = "OC en tránsito afectadas por pedidos ";
        public const string TransitOrderAlertQueryValue = "oc-transito";

        /// <summary>En .NET 7 SupplyParameterFromQuery solo se aplica junto con [Parameter].</summary>
        [Parameter]
        [SupplyParameterFromQuery(Name = "alerta")]
        public string? Alerta { get; set; }

        #region Global Variables
        protected StatusDocumentType pendingStatusOrder;
        List<DataTimer> Timers;
        readonly GridTimer GridTimer = new GridTimer("Dahsboard-GridTimer");
        private MemoryCacheEntryOptions _cacheEntryOptions;
        protected bool isLoadingInProgress;
        
        protected bool minimumQuantityNotificatioVisible;
        protected bool minimumLocalWarehouseQuantityNotificatioVisible;
        protected bool LocalWarehouseNotificatioVisible;
        protected bool userAlarmNotificationVisible;
        protected bool outOfStockNotificatioVisible;
        protected bool expiredReservationNotificationVisible;
        protected bool customerOrderExpirationNotificationVisible;
        protected bool purchaseOrderExpirationNotificationVisible;
        protected bool pendingApprovalPurchaseOrderNotificationVisible;
        protected bool purchaseOrderTransitAlarmNotificationsVisible;
        protected bool transitOrderAlertNotificationsVisible;
        protected bool emailErrorNotificationsVisible;
        protected bool confirmedPurchaseOrderNotificationsVisible;
        protected bool automaticInProcessModificationNotificationsVisible;

        /// <summary>Pestaña seleccionada al entrar: la primera que el usuario puede ver (-1 = ninguna).</summary>
        protected int selectedTabIndex = -1;

        protected bool minimumQuantityAlertVisible;
        protected bool minimumLocalWarehouseQuantityAlertVisible;
        protected bool LocalWarehouseAlertVisible;
        protected bool outOfStockAlertVisible;
        protected bool userAlarmAlertVisible;
        protected bool expiredReservationAlertVisible;
        protected bool customerOrderExpirationAlertVisible;
        protected bool purchaseOrderExpirationAlertVisible;
        protected bool pendingApprovalPurchaseOrderAlertVisible;
        protected bool purchaseOrderTransitAlertVisible;
        protected bool transitOrderAlertVisible;
        protected bool emailErrorAlertVisible;
        protected bool confirmedPurchaseOrderAlertVisible;
        protected bool automaticInProcessModificationAlertVisible;

        protected MinimumQuantityNotifications minimumQuantityNotifications;
        protected MinimumLocalWarehouseQuantityNotifications minimumLocalWarehouseQuantityNotifications;
        protected LocalWarehouseNotifications localWarehouseNotifications;
        protected UserAlarmNotifications userAlarmNotifications;
        protected OutOfStockNotifications outOfStockNotifications;
        protected ExpiredReservationNotifications expiredReservationNotifications;
        protected CustomerOrderExpirationNotifications customerOrderExpirationNotifications;
        protected PurchaseOrderExpirationNotifications purchaseOrderExpirationNotifications;
        protected PendingApprovalPurchaseOrderNotifications pendingApprovalPurchaseOrderNotifications;
        protected PurchaseOrderTransitAlarmNotifications purchaseOrderTransitAlarmNotifications;
        protected TransitOrderAlertNotifications transitOrderAlertNotifications;
        protected EmailWithErrorNotifications emailWithErrorNotifications;
        protected ConfirmedPurchaseOrderNotifications confirmedPurchaseOrderNotifications;
        protected AutomaticInProcessModificationNotifications automaticInProcessModificationNotifications;

        #endregion

        #region Overrides
        protected override async Task OnInitializedAsync()
        {
            try
            {
                await SetPermissions();
                isLoadingInProgress = true;
                Timers = TimerPreferenceService.Timers;
                await InitializeGridTimers();
                pendingStatusOrder = await DashBoardService.FindByDocumentAndOrderAsync((await DashBoardService.FindByCodeAsync("O")).DocumentTypeId, 1);
                _cacheEntryOptions = new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromDays(1) };
            }
            finally
            {
                isLoadingInProgress = false;
            }
        }
        #endregion

        #region Events
        protected async Task SetPermissions()
        {
            minimumQuantityNotificatioVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por cantidades mínimas");
            minimumLocalWarehouseQuantityNotificatioVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por cantidad mínima bodega local");
            LocalWarehouseNotificatioVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por ingreso de mercancía a bodega local");
            userAlarmNotificationVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por alarmas del día");
            outOfStockNotificatioVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por artículos sin disponible");
            expiredReservationNotificationVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por reservas vencidas");
            customerOrderExpirationNotificationVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por pedidos vencidos");
            purchaseOrderExpirationNotificationVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por órdenes próximas a su vencimiento");
            pendingApprovalPurchaseOrderNotificationVisible = Security.IsInRole("Administrador", "Aprobación de ajustes en órdenes de compra");
            transitOrderAlertNotificationsVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por OC en tránsito afectadas por pedidos anulados");
            purchaseOrderTransitAlarmNotificationsVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por alarmas de órdenes modificadas con afectación en pedido");
            emailErrorNotificationsVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por envio de correo con error");
            confirmedPurchaseOrderNotificationsVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por creación automática de traslados a proceso");
            automaticInProcessModificationNotificationsVisible = Security.IsInRole("Administrador", "Consulta de notificaciones por modificaciones automáticas de traslados a proceso");

            selectedTabIndex = GetFirstVisibleTabIndex();
            if (Alerta == TransitOrderAlertQueryValue && transitOrderAlertNotificationsVisible)
                selectedTabIndex = TransitOrderAlertTabIndex;
        }

        /// <summary>Posición de la pestaña de alertas de OC en tránsito en Index.razor (mismo orden que TabsVisibility).</summary>
        private const int TransitOrderAlertTabIndex = 12;

        /// <summary>
        /// Índice de la primera pestaña visible para el usuario, en el mismo orden en que se declaran en Index.razor.
        /// Sin pestañas visibles devuelve -1 (no se muestra ningún tablero).
        /// </summary>
        private int GetFirstVisibleTabIndex() => Array.IndexOf(TabsVisibility(), true);

        private bool[] TabsVisibility()
        {
            return new[]
            {
                pendingApprovalPurchaseOrderNotificationVisible,
                minimumQuantityNotificatioVisible,
                outOfStockNotificatioVisible,
                LocalWarehouseNotificatioVisible,
                userAlarmNotificationVisible,
                minimumLocalWarehouseQuantityNotificatioVisible,
                expiredReservationNotificationVisible,
                confirmedPurchaseOrderNotificationsVisible,
                customerOrderExpirationNotificationVisible,
                automaticInProcessModificationNotificationsVisible,
                purchaseOrderExpirationNotificationVisible,
                purchaseOrderTransitAlarmNotificationsVisible,
                transitOrderAlertNotificationsVisible,
                emailErrorNotificationsVisible
            };
        }

        async Task InitializeGridTimers()
        {
            await GridTimer.InitializeTimer(TimerPreferenceService.GetTimerPreferences(GridTimer.Key), async (sender, e) =>
            {
                await InvokeAsync(async () =>
                {
                    GridTimer.IsLoading = true;
                    try
                    {
                        StateHasChanged();
                        await GridData_Update();
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError(ex, "Unable to update data for Dashboard Data");
                        NotificationService.Notify(new NotificationMessage
                        {
                            Summary = "Actualización de información",
                            Severity = NotificationSeverity.Error,
                            Detail = $"No se ha podido actualizar la información, favor intente manualmente."
                        });
                    }
                    finally
                    {
                        GridTimer.IsLoading = false;
                        StateHasChanged();
                    }
                });
            });
        }

        private async Task GridData_Update()
        {
            GridTimer.LastUpdate = DateTime.Now;
            Console.WriteLine($"{GridTimer.LastUpdate}");
            if (minimumQuantityNotificatioVisible) await minimumQuantityNotifications.Update();
            if (minimumLocalWarehouseQuantityNotificatioVisible) await minimumLocalWarehouseQuantityNotifications.Update();
            if (LocalWarehouseNotificatioVisible) await localWarehouseNotifications.Update(); 
            if (userAlarmNotificationVisible) await userAlarmNotifications.Update();
            if (outOfStockNotificatioVisible) await outOfStockNotifications.Update();
            if (expiredReservationNotificationVisible) await expiredReservationNotifications.Update();
            if (customerOrderExpirationNotificationVisible) await customerOrderExpirationNotifications.Update();
            if (purchaseOrderExpirationNotificationVisible) await purchaseOrderExpirationNotifications.Update();
            if (pendingApprovalPurchaseOrderNotificationVisible) await pendingApprovalPurchaseOrderNotifications.Update();
            if (purchaseOrderTransitAlarmNotificationsVisible) await purchaseOrderTransitAlarmNotifications.Update();
            if (transitOrderAlertNotificationsVisible) await transitOrderAlertNotifications.Update();
            if (emailErrorNotificationsVisible) await emailWithErrorNotifications.Update();
            if (confirmedPurchaseOrderNotificationsVisible) await confirmedPurchaseOrderNotifications.Update();
            if (automaticInProcessModificationNotificationsVisible) await automaticInProcessModificationNotifications.Update();
        }
        protected async Task GridaData_UpdateOnTimerChange(object value)
        {
            var milliseconds = (double)value;
            GridTimer.UpdateTimerInterval(milliseconds);
            TimerPreferenceService.UpdateTimerPreferences(GridTimer.Key, milliseconds);
        }

        public void Dispose()
        {
            GridTimer.Dispose();
        }
        #endregion               

        protected async Task AlertClick(int idObject)
        {
            await UpdateAlert((idObject, false));            
        }

        protected async Task UpdateAlert((int idObject, bool value) data) 
        {
            var idObject = data.idObject;
            var value = data.value;

            switch (idObject)
            {
                case 1:
                    minimumQuantityAlertVisible = value;
                    break;
                case 2:
                    outOfStockAlertVisible = value;
                    break;
                case 3:
                    userAlarmAlertVisible = value;
                    break;
                case 4:
                    expiredReservationAlertVisible = value;
                    break;
                case 5:
                    customerOrderExpirationAlertVisible = value;
                    break;
                case 6:
                    purchaseOrderExpirationAlertVisible = value;
                    break;
                case 7:
                    purchaseOrderTransitAlertVisible = value;
                    break;
                case 8:
                    emailErrorAlertVisible = value;
                    break;
                case 9:
                    minimumLocalWarehouseQuantityAlertVisible = value;
                    break;
                case 10:
                    LocalWarehouseAlertVisible = value;
                    break;
                case 11:
                    confirmedPurchaseOrderAlertVisible = value;
                    break;
                case 12:
                    automaticInProcessModificationAlertVisible = value;
                    break;
                case 13:
                    pendingApprovalPurchaseOrderAlertVisible = value;
                    break;
                case TransitOrderAlertNotifications.AlertId:
                    transitOrderAlertVisible = value;
                    break;
                default:
                    break;
            }
        }
    }
}