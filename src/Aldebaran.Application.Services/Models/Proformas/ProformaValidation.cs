namespace Aldebaran.Application.Services.Models.Proformas
{
    /// <summary>Estado de una línea de la OC temporal (columna LINE_STATUS).</summary>
    public enum ProformaLineStatus
    {
        /// <summary>I: artículo y referencia identificados sin alertas.</summary>
        Identified = 'I',
        /// <summary>R: requiere que el usuario revise o complete la línea.</summary>
        ToReview = 'R',
        /// <summary>N: el código de la proforma no existe como artículo.</summary>
        NotFound = 'N',
        /// <summary>B: el artículo o la referencia están inactivos.</summary>
        Blocked = 'B',
        /// <summary>X: excluida por el usuario (no pasa a la OC).</summary>
        Excluded = 'X'
    }

    /// <summary>Referencia de Aldebaran que puede corresponder a una línea de la proforma.</summary>
    public sealed record ProformaCatalogReference(int ReferenceId, string ReferenceName, bool IsActive, bool IsProviderReference);

    /// <summary>Artículo de Aldebaran (por referencia interna) con sus referencias.</summary>
    public sealed record ProformaCatalogItem(int ItemId, string InternalReference, string ItemName, bool IsActive, IReadOnlyList<ProformaCatalogReference> References);

    /// <summary>Línea de la proforma validada contra Aldebaran.</summary>
    public sealed class ProformaValidatedLine
    {
        public ProformaReadLine Read { get; init; } = null!;
        public ProformaLineStatus Status { get; set; }
        public int? ItemId { get; set; }
        public int? ReferenceId { get; set; }
        public string? ReferenceName { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
        /// <summary>Números de línea de la proforma que forman esta línea (más de uno si se consolidó).</summary>
        public List<int> SourceLines { get; } = new();
        /// <summary>Filas del documento (base 1) de donde salió la línea.</summary>
        public List<int> SourceRows { get; } = new();
        public List<string> Notes { get; } = new();
        public string? Note => Notes.Count == 0 ? null : string.Join(" ", Notes);
    }

    /// <summary>Resultado de validar una proforma: alertas del encabezado y líneas.</summary>
    public sealed class ProformaValidationResult
    {
        public ProformaReading Reading { get; init; } = null!;
        public List<string> HeaderAlerts { get; } = new();
        public List<ProformaValidatedLine> Lines { get; } = new();
        public bool HasAlerts => HeaderAlerts.Count > 0 || Lines.Any(l => l.Status != ProformaLineStatus.Identified && l.Status != ProformaLineStatus.Excluded);
    }
}
