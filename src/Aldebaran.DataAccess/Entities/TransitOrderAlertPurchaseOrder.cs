namespace Aldebaran.DataAccess.Entities
{
    /// <summary>OC en tránsito de la referencia al momento de la alerta (foto: no cambia si la OC cambia después).</summary>
    public class TransitOrderAlertPurchaseOrder
    {
        public int TransitOrderAlertPurchaseOrderId { get; set; }
        public int TransitOrderAlertDetailId { get; set; }
        public int PurchaseOrderId { get; set; }
        public DateTime RequestDate { get; set; }
        public DateTime ExpectedReceiptDate { get; set; }
        public int TransitQuantity { get; set; }

        public TransitOrderAlertDetail TransitOrderAlertDetail { get; set; } = null!;
        public PurchaseOrder PurchaseOrder { get; set; } = null!;
    }
}
