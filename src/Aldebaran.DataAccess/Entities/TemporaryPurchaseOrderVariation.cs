using Aldebaran.DataAccess.Core;

namespace Aldebaran.DataAccess.Entities
{
    /// <summary>Variación aplicada a una OC al aprobar un ajuste desde proforma (dbo.TEMPORARY_PURCHASE_ORDER_VARIATIONS).</summary>
    public class TemporaryPurchaseOrderVariation : ITrackeable
    {
        public int TemporaryPurchaseOrderVariationId { get; set; }
        public int TemporaryPurchaseOrderId { get; set; }
        /// <summary>A agregada, R retirada, Q cantidad, C costo unitario, X costos adicionales.</summary>
        public string VariationType { get; set; } = null!;
        public int? ReferenceId { get; set; }
        public int? PreviousQuantity { get; set; }
        public int? NewQuantity { get; set; }
        public decimal? PreviousValue { get; set; }
        public decimal? NewValue { get; set; }
    }
}
