using Aldebaran.Application.Services;
using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Radzen;

namespace Aldebaran.Web.Pages.ProformaPages
{
    /// <summary>Carga de una proforma: lee el archivo, valida las líneas y crea la orden de compra temporal.</summary>
    public partial class ProformaLoadPage : ComponentBase
    {
        #region Injections
        [Inject]
        protected ILogger<ProformaLoadPage> Logger { get; set; }

        [Inject]
        protected SecurityService Security { get; set; }

        [Inject]
        protected IEmployeeService EmployeeService { get; set; }

        [Inject]
        protected IProformaLoadService ProformaLoadService { get; set; }

        [Inject]
        protected NavigationManager NavigationManager { get; set; }

        [Inject]
        protected DialogService DialogService { get; set; }
        #endregion

        /// <summary>Abierta como diálogo desde Proformas cargadas (el título lo muestra el diálogo).</summary>
        [Parameter]
        public bool InDialog { get; set; }

        #region Variables
        protected IBrowserFile SelectedFile;
        protected IReadOnlyList<ProformaProvider> Providers = Array.Empty<ProformaProvider>();
        protected int? ProviderId;
        protected string ProformaNumber;
        protected string OriginalFileName;
        protected ProformaLoadResult Result;
        protected bool IsLoading;
        protected bool IsErrorVisible;
        protected string Error;
        #endregion

        protected override async Task OnInitializedAsync()
        {
            try
            {
                Providers = await ProformaLoadService.GetProvidersAsync();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(OnInitializedAsync));
                ShowError("No se pudieron cargar los proveedores. Intente de nuevo o contacte al administrador.");
            }
        }

        /// <summary>Proveedor, número y archivo son obligatorios: con proveedor y número se cruza la OC existente.</summary>
        protected bool CanLoad => SelectedFile != null && ProformaEnteredHeaderRules.Validate(ProviderId, ProformaNumber) == null;

        protected void ClearResult() => Result = null;

        /// <summary>Abre la revisión de la OC temporal recién creada (cierra la ventana si la carga se hizo como diálogo).</summary>
        protected void OpenReview()
        {
            if (Result?.TemporaryPurchaseOrderId == null)
                return;
            if (InDialog)
                DialogService.Close();
            NavigationManager.NavigateTo($"proforma-orders/{Result.TemporaryPurchaseOrderId}");
        }

        protected void OnFileSelected(InputFileChangeEventArgs args)
        {
            IsErrorVisible = false;
            Result = null;
            SelectedFile = args.File;
            var error = ProformaFileRules.IsAllowedExtension(SelectedFile.Name) && ProformaFileRules.IsAllowedSize(SelectedFile.Size)
                ? null
                : ProformaFileRules.Validate(SelectedFile.Name, SelectedFile.Size, ReadOnlySpan<byte>.Empty);
            if (error != null)
            {
                SelectedFile = null;
                ShowError(error);
            }
        }

        protected async Task LoadAsync()
        {
            if (SelectedFile == null)
                return;
            var enteredError = ProformaEnteredHeaderRules.Validate(ProviderId, ProformaNumber);
            if (enteredError != null)
            {
                ShowError(enteredError);
                return;
            }
            try
            {
                IsLoading = true;
                IsErrorVisible = false;
                Result = null;
                OriginalFileName = SelectedFile.Name;
                var employee = await EmployeeService.FindByLoginUserIdAsync(Security.User.Id)
                               ?? throw new InvalidOperationException("El usuario no tiene un empleado asociado.");
                await using var stream = SelectedFile.OpenReadStream(ProformaFileRules.MaxBytes);
                Result = await ProformaLoadService.LoadAsync(stream, SelectedFile.Name, employee.EmployeeId, ProviderId!.Value, ProformaNumber);
            }
            catch (ArgumentException ex)
            {
                ShowError(ex.Message);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(LoadAsync));
                ShowError("No se pudo cargar la proforma. Intente de nuevo o contacte al administrador.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        protected string StatusSummary => Result == null
            ? string.Empty
            : string.Join(" · ", Result.Validation.Lines.GroupBy(l => l.Status).OrderBy(g => g.Key)
                                       .Select(g => $"{g.Count()} {ProformaLineStatusText.Label(g.Key).ToLowerInvariant()}"));

        public static BadgeStyle BadgeStyleFor(ProformaLineStatus status) => status switch
        {
            ProformaLineStatus.Identified => BadgeStyle.Success,
            ProformaLineStatus.ToReview => BadgeStyle.Warning,
            ProformaLineStatus.NotFound => BadgeStyle.Danger,
            ProformaLineStatus.Blocked => BadgeStyle.Danger,
            _ => BadgeStyle.Light
        };

        private void ShowError(string message)
        {
            Error = message;
            IsErrorVisible = true;
        }
    }
}
