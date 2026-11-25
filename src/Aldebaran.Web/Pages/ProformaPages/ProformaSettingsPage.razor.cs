using Aldebaran.Application.Services;
using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Microsoft.AspNetCore.Components;
using Radzen;
using ServiceModel = Aldebaran.Application.Services.Models;

namespace Aldebaran.Web.Pages.ProformaPages
{
    /// <summary>Parámetros de la carga de proformas (bodega por defecto).</summary>
    public partial class ProformaSettingsPage : ComponentBase
    {
        #region Injections
        [Inject]
        protected ILogger<ProformaSettingsPage> Logger { get; set; }

        [Inject]
        protected NotificationService NotificationService { get; set; }

        [Inject]
        protected IProformaSettingsService ProformaSettingsService { get; set; }

        [Inject]
        protected IWarehouseService WarehouseService { get; set; }
        #endregion

        #region Variables
        protected ProformaSettings Settings = new();
        protected IEnumerable<ServiceModel.Warehouse> Warehouses = Array.Empty<ServiceModel.Warehouse>();
        protected bool IsLoading;
        protected bool IsSaving;
        protected bool IsErrorVisible;
        protected string Error;
        #endregion

        protected override async Task OnInitializedAsync()
        {
            try
            {
                IsLoading = true;
                Warehouses = await WarehouseService.GetAsync();
                Settings = await ProformaSettingsService.GetAsync();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(OnInitializedAsync));
                ShowError(ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        protected async Task SaveAsync()
        {
            try
            {
                IsSaving = true;
                IsErrorVisible = false;
                await ProformaSettingsService.UpdateAsync(Settings);
                NotificationService.Notify(new NotificationMessage { Severity = NotificationSeverity.Success, Summary = "Parámetros de proformas", Detail = "Parámetros guardados correctamente." });
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(SaveAsync));
                ShowError(ex.Message);
            }
            finally
            {
                IsSaving = false;
            }
        }

        private void ShowError(string message)
        {
            Error = message;
            IsErrorVisible = true;
        }
    }
}
