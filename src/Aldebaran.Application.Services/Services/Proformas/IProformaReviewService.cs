using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Revisión de una OC temporal: consultar, corregir encabezado y líneas y alimentar el diccionario.</summary>
    public interface IProformaReviewService
    {
        Task<ProformaReview?> GetAsync(int temporaryPurchaseOrderId, CancellationToken ct = default);
        Task<IReadOnlyList<ProformaReferenceOption>> GetReferencesAsync(int providerId, CancellationToken ct = default);
        /// <summary>Lanza ArgumentException si los datos no son válidos o la proforma (proveedor + número) ya existe en otra OC temporal.</summary>
        Task UpdateHeaderAsync(int temporaryPurchaseOrderId, ProformaReviewHeader header, CancellationToken ct = default);
        Task<ProformaReviewLine> UpdateLineAsync(int temporaryPurchaseOrderId, int detailId, ProformaLineEdit edit, CancellationToken ct = default);
        Task<ProformaReviewLine> AddLineAsync(int temporaryPurchaseOrderId, ProformaLineEdit edit, CancellationToken ct = default);
        /// <summary>Guarda en el diccionario que el término de la proforma corresponde al nombre de la referencia.</summary>
        /// <summary>Historial (Track) de la OC temporal y sus líneas.</summary>
        Task<IReadOnlyList<Models.TrackLogs.TrackEntry>> GetHistoryAsync(int temporaryPurchaseOrderId, CancellationToken ct = default);

        Task LearnTermAsync(string sourceTerm, string referenceName, CancellationToken ct = default);
    }
}
