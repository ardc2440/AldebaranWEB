using Aldebaran.DataAccess.Core;

namespace Aldebaran.DataAccess.Entities
{
    /// <summary>Línea de una orden de compra temporal: lo leído de la proforma y lo resuelto (dbo.TEMPORARY_PURCHASE_ORDER_DETAILS).</summary>
    public class TemporaryPurchaseOrderDetail : ITrackeable
    {
        public int TemporaryPurchaseOrderDetailId { get; set; }
        public int TemporaryPurchaseOrderId { get; set; }
        public short LineNumber { get; set; }
        public string? SourceLines { get; set; }
        /// <summary>Filas del documento (base 1) separadas por coma.</summary>
        public string? SourceRows { get; set; }
        public string? ReadCode { get; set; }
        public string? ReadReference { get; set; }
        public string? ReadDescription { get; set; }
        public decimal? ReadQuantity { get; set; }
        public decimal? ReadUnitCost { get; set; }
        public decimal? ReadAmount { get; set; }
        public int? ReferenceId { get; set; }
        public short? WarehouseId { get; set; }
        public int? RequestedQuantity { get; set; }
        public decimal? UnitCost { get; set; }
        /// <summary>I = Identificada, R = Por revisar, N = No encontrada, B = Bloqueada, X = Excluida.</summary>
        public string LineStatus { get; set; } = null!;
        public string? StatusNote { get; set; }
        public bool IsAddedByUser { get; set; }
        public bool IsUserModified { get; set; }
        public TemporaryPurchaseOrder TemporaryPurchaseOrder { get; set; } = null!;
        public ItemReference? ItemReference { get; set; }
    }
}
