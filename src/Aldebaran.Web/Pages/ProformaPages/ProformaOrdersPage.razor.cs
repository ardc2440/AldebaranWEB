using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace Aldebaran.Web.Pages.ProformaPages
{
    /// <summary>Consulta de las proformas cargadas (OC temporales) y acceso a la carga de una nueva.</summary>
    public partial class ProformaOrdersPage : ComponentBase
    {
        #region Injections
        [Inject]
        protected ILogger<ProformaOrdersPage> Logger { get; set; }

        [Inject]
        protected SecurityService Security { get; set; }

        [Inject]
        protected DialogService DialogService { get; set; }

        [Inject]
        protected NavigationManager NavigationManager { get; set; }

        [Inject]
        protected ITemporaryPurchaseOrderService TemporaryPurchaseOrderService { get; set; }
        #endregion

        #region Variables
        protected TemporaryPurchaseOrderFilter Filter = new();
        protected IReadOnlyList<TemporaryPurchaseOrderSummary> Orders = Array.Empty<TemporaryPurchaseOrderSummary>();
        protected IEnumerable<object> StatusOptions = TemporaryPurchaseOrderStatusText.Options.Select(o => new { o.Value, o.Text }).ToList();
        protected bool IsLoading;
        protected bool IsErrorVisible;
        protected string Error;
        #endregion

        protected bool CanLoad => Security.IsInRole("Administrador", "Cargar proformas");

        protected override async Task OnInitializedAsync() => await SearchAsync();

        protected async Task SearchAsync()
        {
            try
            {
                IsLoading = true;
                IsErrorVisible = false;
                Orders = await TemporaryPurchaseOrderService.SearchAsync(Filter);
            }
            catch (ArgumentException ex)
            {
                ShowError(ex.Message);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(SearchAsync));
                ShowError("No se pudo consultar las proformas cargadas.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        protected async Task OpenLoadDialogAsync()
        {
            await DialogService.OpenAsync<ProformaLoadPage>("Cargar proforma", new Dictionary<string, object> { { nameof(ProformaLoadPage.InDialog), true } }, new DialogOptions { Width = "1200px", Resizable = true, Draggable = true });
            await SearchAsync();
        }

        protected static BadgeStyle StatusStyle(string status) => status switch
        {
            TemporaryPurchaseOrderStatusText.Pending => BadgeStyle.Warning,
            TemporaryPurchaseOrderStatusText.Approved => BadgeStyle.Success,
            _ => BadgeStyle.Light
        };

        private void ShowError(string message)
        {
            Error = message;
            IsErrorVisible = true;
        }
    }
}
