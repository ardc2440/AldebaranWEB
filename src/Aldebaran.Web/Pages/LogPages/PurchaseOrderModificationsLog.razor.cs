using Aldebaran.Application.Services;
using Aldebaran.Web.Resources.LocalizedControls;
using Microsoft.AspNetCore.Components;
using Radzen;
using ServiceModel = Aldebaran.Application.Services.Models;

namespace Aldebaran.Web.Pages.LogPages
{
    public partial class PurchaseOrderModificationsLog
    {
        #region Injections
        [Inject]
        protected ILogger<PurchaseOrderModificationsLog> Logger { get; set; }

        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        protected NavigationManager NavigationManager { get; set; }

        [Inject]
        protected TooltipService TooltipService { get; set; }

        [Inject]
        protected IPurchaseOrderService PurchaseOrderService { get; set; }
        #endregion

        #region Variables
        protected IEnumerable<ServiceModel.ModifiedPurchaseOrder> ModifiedPurchaseOrders;

        /// <summary>RQM OC desde proformas (CC001): modificaciones hechas al aplicar un ajuste desde proforma; las demás son manuales.</summary>
        protected IReadOnlyDictionary<int, Aldebaran.Application.Services.Proformas.ProformaModificationOrigin> Origins = new Dictionary<int, Aldebaran.Application.Services.Proformas.ProformaModificationOrigin>();

        [Inject]
        protected Aldebaran.Application.Services.Proformas.ITemporaryPurchaseOrderService TemporaryPurchaseOrderService { get; set; }
        protected LocalizedDataGrid<ServiceModel.ModifiedPurchaseOrder> ModifiedPurchaseOrdersDataGrid;
        protected string search = "";
        protected bool isLoadingInProgress;

        protected int skip = 0;
        protected int top = 0;
        protected int count = 0;
        #endregion

        #region Events

        protected async Task LoadData(LoadDataArgs args)
        {
            skip = args.Skip.Value;
            top = args.Top.Value;
            await GetDataLogAsync(search);
        }

        void ShowTooltip(ElementReference elementReference, string content, TooltipOptions options = null) => TooltipService.Open(elementReference, content, options);

        async Task GetDataLogAsync(string searchKey = null, CancellationToken ct = default)
        {
            await Task.Yield();
            (ModifiedPurchaseOrders, count) = await PurchaseOrderService.GetPurchaseOrderModificationsLogAsync(skip, top, searchKey, ct);
            Origins = await TemporaryPurchaseOrderService.GetModificationOriginsAsync(ModifiedPurchaseOrders.Select(m => m.ModifiedPurchaseOrderId).ToList(), ct);
        }

        protected async Task Search(ChangeEventArgs args)
        {
            search = $"{args.Value}";
            await ModifiedPurchaseOrdersDataGrid.GoToPage(0);
            await GetDataLogAsync(search);
        }

        public async Task PurchaseOrderDetailInfo(int PurchaseOrderId)
        {
            var reasonResult = await DialogService.OpenAsync<PurchaseOrderPages.PurchaseOrderDetails>("Detalles de la orden de compra", new Dictionary<string, object> { { "PurchaseOrderId", PurchaseOrderId } }, options: new DialogOptions { CloseDialogOnOverlayClick = false, Width = "800px" });
            if (reasonResult == null)
                return;
        }
        #endregion
    }
}
