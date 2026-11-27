using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace Aldebaran.Web.Pages.ProformaPages
{
    /// <summary>Administración del diccionario de colores de las proformas (Administración &gt; Proformas).</summary>
    public partial class ProformaDictionaryPage : ComponentBase
    {
        [Inject] protected ILogger<ProformaDictionaryPage> Logger { get; set; }
        [Inject] protected NotificationService NotificationService { get; set; }
        [Inject] protected IProformaDictionaryService DictionaryService { get; set; }

        protected IReadOnlyList<ProformaDictionaryEntry> Entries = Array.Empty<ProformaDictionaryEntry>();
        protected ProformaDictionaryEntry Entry = new();
        protected bool IsLoading = true;
        protected bool IsSaving;
        protected bool IsErrorVisible;
        protected string Error;

        protected override async Task OnInitializedAsync() => await LoadAsync();

        protected void Select(ProformaDictionaryEntry e)
        {
            IsErrorVisible = false;
            Entry = new ProformaDictionaryEntry { Id = e.Id, SourceTerm = e.SourceTerm, ReferenceName = e.ReferenceName, IsActive = e.IsActive };
        }

        protected async Task SaveAsync()
        {
            try
            {
                IsSaving = true;
                IsErrorVisible = false;
                await DictionaryService.SaveAsync(Entry);
                NotificationService.Notify(new NotificationMessage { Severity = NotificationSeverity.Success, Summary = "Diccionario de colores", Detail = "Equivalencia guardada." });
                Entry = new();
                await LoadAsync();
            }
            catch (ArgumentException ex)
            {
                ShowError(ex.Message);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(SaveAsync));
                ShowError("No se pudo guardar la equivalencia.");
            }
            finally
            {
                IsSaving = false;
            }
        }

        private async Task LoadAsync()
        {
            try
            {
                IsLoading = true;
                Entries = await DictionaryService.GetAsync();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, nameof(LoadAsync));
                ShowError("No se pudo consultar el diccionario.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void ShowError(string message)
        {
            Error = message;
            IsErrorVisible = true;
        }
    }
}
