namespace Aldebaran.DataAccess.Entities
{
    /// <summary>Referencia del pedido anulado con su cantidad liberada y el disponible resultante.</summary>
    public class TransitOrderAlertDetail
    {
        public int TransitOrderAlertDetailId { get; set; }
        public int TransitOrderAlertId { get; set; }
        public int ReferenceId { get; set; }
        public int ReleasedQuantity { get; set; }
        public int ResultingAvailable { get; set; }

        public TransitOrderAlert TransitOrderAlert { get; set; } = null!;
        public ItemReference ItemReference { get; set; } = null!;
        public ICollection<TransitOrderAlertPurchaseOrder> PurchaseOrders { get; set; } = new List<TransitOrderAlertPurchaseOrder>();
    }
}
