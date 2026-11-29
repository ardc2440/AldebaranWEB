using Aldebaran.Application.Services;
using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Microsoft.AspNetCore.Components;
using Radzen;
using ServiceModel = Aldebaran.Application.Services.Models;

namespace Aldebaran.Web.Pages.ProformaPages
{
    /// <summary>Edición (o alta) de una línea de la OC temporal con la opción de enseñar el término al diccionario.</summary>
    public partial class ProformaLineDialog : ComponentBase
    {
        [Inject] protected ILogger<ProformaLineDialog> Logger { get; set; }
        [Inject] protected DialogService DialogService { get; set; }
        [Inject] protected IProformaReviewService ReviewService { get; set; }
        [Inject] protected IProformaSettingsService SettingsService { get; set; }
        [Inject] protected IWarehouseService WarehouseService { get; set; }

        [Parameter] public int TemporaryPurchaseOrderId { get; set; }
        [Parameter] public int? ProviderId { get; set; }
        /// <summary>Línea a editar; null para agregar una nueva.</summary>
        [Parameter] public ProformaReviewLine Line { get; set; }

        protected ProformaLineEdit Edit = new();
        protected IReadOnlyList<ProformaReferenceOption> References = Array.Empty<ProformaReferenceOption>();
        protected IEnumerable<ServiceModel.Warehouse> Warehouses = Array.Empty<ServiceModel.Warehouse>();
        protected bool Learn;
        protected string Term;
        protected bool IsSaving;
        protected bool IsErrorVisible;
        protected string Error;

        protected string SelectedReferenceName => References.FirstOrDefault(r => r.ReferenceId == Edit.ReferenceId)?.ReferenceName;

        protected override async Task OnInitializedAsync()
        {
            try
            {
                Warehouses = await WarehouseService.GetAsync();
                if (ProviderId != null)
                    References = await ReviewService.GetReferencesAsync(ProviderId.Value);
                else
                    ShowError("Seleccione y guarde primero el proveedor de la proforma en el encabezado.");
                Edit = Line == null
                    ? new ProformaLineEdit { WarehouseId = (await SettingsService.GetAsync()).DefaultWarehouseId }
                    : new ProformaLineEdit { ReferenceId = Line.ReferenceId, WarehouseId = Line.WarehouseId, Quantity = Line.Quantity, UnitCost = Line.UnitCost, Excluded = Line.Status == ProformaLineStatus.Excluded };
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(OnInitializedAsync));
                ShowError("No se pudieron cargar las referencias del proveedor.");
            }
        }

        protected void OnReferenceChanged(object _)
        {
            Learn = Line != null && Line.ReferenceId == null && Edit.ReferenceId != null;
            Term = Learn ? GuessTerm(Line.ReadReference, Line.ReadCode) : null;
        }

        /// <summary>Propone como término la primera palabra del texto leído sin código ni cifras (el usuario lo ajusta).</summary>
        private static string GuessTerm(string readReference, string readCode)
        {
            var words = (readReference ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.All(char.IsLetter) && !string.Equals(w, readCode, StringComparison.OrdinalIgnoreCase)).Take(1);
            var term = string.Join(" ", words).ToLowerInvariant();
            return term.Length > 50 ? term[..50] : term;
        }

        protected async Task SaveAsync()
        {
            try
            {
                IsSaving = true;
                IsErrorVisible = false;
                if (Line == null)
                    await ReviewService.AddLineAsync(TemporaryPurchaseOrderId, Edit);
                else
                    await ReviewService.UpdateLineAsync(TemporaryPurchaseOrderId, Line.DetailId, Edit);
                if (Learn && !string.IsNullOrWhiteSpace(Term) && SelectedReferenceName != null)
                    await ReviewService.LearnTermAsync(Term, SelectedReferenceName);
                DialogService.Close(true);
            }
            catch (ArgumentException ex)
            {
                ShowError(ex.Message);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(SaveAsync));
                ShowError("No se pudo guardar la línea.");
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
