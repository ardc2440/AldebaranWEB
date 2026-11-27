namespace Aldebaran.Application.Services.Models.Proformas
{
    /// <summary>Resultado de cargar una proforma: la OC temporal creada (si no estaba ya cargada) y lo validado.</summary>
    public sealed class ProformaLoadResult
    {
        public int? TemporaryPurchaseOrderId { get; init; }
        public string? FileName { get; init; }
        public bool IsDuplicate { get; init; }
        public ProformaValidationResult Validation { get; init; } = null!;
        public decimal CalculatedTotal { get; init; }
        public string? ProviderName { get; init; }
    }

    /// <summary>Texto y estilo de cada estado de línea para mostrar en pantalla.</summary>
    public static class ProformaLineStatusText
    {
        public static string Label(ProformaLineStatus status) => status switch
        {
            ProformaLineStatus.Identified => "Identificada",
            ProformaLineStatus.ToReview => "Por revisar",
            ProformaLineStatus.NotFound => "No encontrada",
            ProformaLineStatus.Blocked => "Bloqueada",
            ProformaLineStatus.Excluded => "Excluida",
            _ => status.ToString()
        };    }
}
