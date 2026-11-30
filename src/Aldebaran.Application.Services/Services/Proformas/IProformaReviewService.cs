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

        /// <summary>
        /// Ajuste de una OC manual: retira de la OC una referencia que no trae la proforma (se agrega como línea excluida con
        /// la cantidad, bodega y costo de la OC, para que quede la decisión y su historia).
        /// </summary>
        Task RemovePurchaseOrderReferenceAsync(int temporaryPurchaseOrderId, int referenceId, CancellationToken ct = default);

        /// <summary>Ajuste de una OC manual: deshace el retiro (la referencia se conserva en la OC sin cambios).</summary>
        Task KeepPurchaseOrderReferenceAsync(int temporaryPurchaseOrderId, int referenceId, CancellationToken ct = default);
        /// <summary>Guarda en el diccionario que el término de la proforma corresponde al nombre de la referencia.</summary>
        /// <summary>Historial (Track) de la OC temporal y sus líneas.</summary>
        Task<IReadOnlyList<Models.TrackLogs.TrackEntry>> GetHistoryAsync(int temporaryPurchaseOrderId, CancellationToken ct = default);

        /// <summary>Vista previa HTML del archivo de la proforma (Word o Excel); null si el navegador lo muestra (PDF, imagen) o no se pudo generar.</summary>
        /// <remarks>No usa la base de datos: se puede ejecutar en paralelo con la carga de la página.</remarks>
        Task<string?> GetPreviewHtmlAsync(string fileName, CancellationToken ct = default);

        Task LearnTermAsync(string sourceTerm, string referenceName, CancellationToken ct = default);
    }
}
