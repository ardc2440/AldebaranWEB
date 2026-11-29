using Aldebaran.DataAccess.Core;
using Aldebaran.DataAccess.Core.Atributes;

namespace Aldebaran.DataAccess.Entities
{
    /// <summary>Orden de compra temporal creada desde una proforma (dbo.TEMPORARY_PURCHASE_ORDERS).</summary>
    public class TemporaryPurchaseOrder : ITrackeable
    {
        public int TemporaryPurchaseOrderId { get; set; }
        public string FileName { get; set; } = null!;
        public string OriginalFileName { get; set; } = null!;
        public int? ProviderId { get; set; }
        public string? ProformaNumber { get; set; }
        public DateTime? ProformaDate { get; set; }
        public int? ReadProviderId { get; set; }
        public string? ReadProformaNumber { get; set; }
        public DateTime? ReadProformaDate { get; set; }
        /// <summary>Filas del documento tal como se leyeron (JSON). Enmascarado en el Track para no repetir el documento en cada cambio.</summary>
        [TrackMasked]
        public string? ReadContent { get; set; }
        public DateTime? RequestDate { get; set; }
        public DateTime? ExpectedReceiptDate { get; set; }
        public int? ForwarderAgentId { get; set; }
        public short? ShipmentForwarderAgentMethodId { get; set; }
        public string? ImportNumber { get; set; }
        public string? EmbarkationPort { get; set; }
        public decimal? ProformaTotal { get; set; }
        public decimal AdditionalCost { get; set; }
        public decimal TotalValue { get; set; }
        public bool DifferenceAccepted { get; set; }
        /// <summary>P = Pendiente, A = Aprobada (convertida en OC), D = Descartada.</summary>
        public string Status { get; set; } = "P";
        public int? PurchaseOrderId { get; set; }
        /// <summary>Versión de ajuste: la OC en tránsito que ajusta esta proforma modificada (null = carga inicial).</summary>
        public int? AdjustsPurchaseOrderId { get; set; }
        /// <summary>1 = carga inicial; 2, 3... = ajustes.</summary>
        public short VersionNumber { get; set; } = 1;
        /// <summary>Modificación de la OC (log de modificaciones) que generó el ajuste aprobado.</summary>
        public int? ModifiedPurchaseOrderId { get; set; }
        public int EmployeeId { get; set; }
        public DateTime CreationDate { get; set; }
        public int? ClosedByEmployeeId { get; set; }
        public DateTime? ClosingDate { get; set; }
        public string? ClosingReason { get; set; }
        public Provider? Provider { get; set; }
        public PurchaseOrder? PurchaseOrder { get; set; }
        public PurchaseOrder? AdjustsPurchaseOrder { get; set; }
        public ICollection<TemporaryPurchaseOrderVariation> Variations { get; set; } = new List<TemporaryPurchaseOrderVariation>();
        public ICollection<TemporaryPurchaseOrderDetail> Details { get; set; } = new List<TemporaryPurchaseOrderDetail>();
    }
}
