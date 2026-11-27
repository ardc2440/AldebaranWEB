namespace Aldebaran.Application.Services.Models.Proformas
{
    /// <summary>OC temporal para la revisión lado a lado: encabezado (vigente y leído), líneas y filas leídas.</summary>
    public sealed class ProformaReview
    {
        public int TemporaryPurchaseOrderId { get; init; }
        public string Status { get; init; } = null!;
        public bool IsEditable => Status == TemporaryPurchaseOrderStatusText.Pending;
        public string FileName { get; init; } = null!;
        public string OriginalFileName { get; init; } = null!;
        public bool IsPdf => FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
        public bool IsImage => FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || FileName.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase);
        public ProformaReviewHeader Header { get; init; } = new();
        public int? ReadProviderId { get; init; }
        public string? ReadProviderName { get; init; }
        public string? ReadProformaNumber { get; init; }
        public DateTime? ReadProformaDate { get; init; }
        public decimal? ProformaTotal { get; init; }
        public decimal TotalValue { get; init; }
        public int? PurchaseOrderId { get; init; }
        public string? PurchaseOrderNumber { get; init; }
        public string? ClosingReason { get; init; }
        public int? AdjustsPurchaseOrderId { get; init; }
        public string? AdjustsPurchaseOrderNumber { get; init; }
        public short VersionNumber { get; init; } = 1;
        public bool IsAdjustment => AdjustsPurchaseOrderId != null;
        /// <summary>OC ligada (creada o ajustada) para mostrar el historial de versiones.</summary>
        public int? LinkedPurchaseOrderId => AdjustsPurchaseOrderId ?? PurchaseOrderId;
        public List<ProformaReviewLine> Lines { get; } = new();
        public IReadOnlyList<IReadOnlyList<string>> Rows { get; init; } = Array.Empty<IReadOnlyList<string>>();
    }

    /// <summary>Datos editables del encabezado de la OC temporal.</summary>
    public sealed class ProformaReviewHeader
    {
        public int? ProviderId { get; set; }
        public string? ProformaNumber { get; set; }
        public DateTime? ProformaDate { get; set; }
        public DateTime? RequestDate { get; set; }
        public DateTime? ExpectedReceiptDate { get; set; }
        public int? ForwarderAgentId { get; set; }
        public short? ShipmentForwarderAgentMethodId { get; set; }
        public string? ImportNumber { get; set; }
        public string? EmbarkationPort { get; set; }
        public decimal AdditionalCost { get; set; }
        public bool DifferenceAccepted { get; set; }
    }

    /// <summary>Línea de la OC temporal en la revisión: lo leído y lo vigente.</summary>
    public sealed class ProformaReviewLine
    {
        public int DetailId { get; init; }
        public short LineNumber { get; init; }
        public string? SourceLines { get; init; }
        public IReadOnlyList<int> SourceRows { get; init; } = Array.Empty<int>();
        public string? ReadCode { get; init; }
        public string? ReadReference { get; init; }
        public string? ReadDescription { get; init; }
        public decimal? ReadQuantity { get; init; }
        public decimal? ReadUnitCost { get; init; }
        public decimal? ReadAmount { get; init; }
        public int? ReferenceId { get; set; }
        public string? ReferenceText { get; set; }
        public short? WarehouseId { get; set; }
        public int? Quantity { get; set; }
        public decimal? UnitCost { get; set; }
        public ProformaLineStatus Status { get; set; }
        public string? Note { get; set; }
        public bool IsAddedByUser { get; init; }
        public bool IsUserModified { get; set; }
        public decimal Amount => (Quantity ?? 0) * (UnitCost ?? 0);
    }

    /// <summary>Cambios del usuario a una línea (o una línea nueva).</summary>
    public sealed class ProformaLineEdit
    {
        public int? ReferenceId { get; set; }
        public short? WarehouseId { get; set; }
        public int? Quantity { get; set; }
        public decimal? UnitCost { get; set; }
        public bool Excluded { get; set; }
    }

    /// <summary>Referencia que se puede elegir para una línea (asociada al proveedor).</summary>
    public sealed record ProformaReferenceOption(int ReferenceId, string InternalReference, string ItemName, string ReferenceName, bool IsActive)
    {
        public string Text => $"[{InternalReference}] {ItemName} - {ReferenceName}{(IsActive ? string.Empty : " (inactiva)")}";
    }
}
