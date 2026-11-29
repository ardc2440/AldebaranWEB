using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Valida la lectura de una proforma contra Aldebaran (artículos, referencias, proveedor y diccionario).</summary>
    public interface IProformaValidationService
    {
        /// <summary>Diccionario activo: término de la proforma (normalizado) → nombres de referencia de Aldebaran.</summary>
        Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> GetDictionaryAsync(CancellationToken ct = default);

        /// <summary>Valida las líneas, consolida las referencias repetidas y genera las alertas del encabezado.</summary>
        Task<ProformaValidationResult> ValidateAsync(ProformaReading reading, bool isDuplicate, CancellationToken ct = default);
    }
}
