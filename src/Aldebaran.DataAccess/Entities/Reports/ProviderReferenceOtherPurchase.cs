namespace Aldebaran.DataAccess.Entities.Reports
{
    /// <summary>
    /// Fila de SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES: una orden de compra (no cancelada) de una referencia
    /// del proveedor consultado hecha a otro proveedor.
    /// </summary>
    public class ProviderReferenceOtherPurchase
    {
        /// <summary>Proveedor consultado en el reporte (dueño de la referencia en provider_references).</summary>
        public int ProviderId { get; set; }
        public int ReferenceId { get; set; }
        public int PurchaseOrderId { get; set; }
        public string OrderNumber { get; set; } = null!;
        public DateTime RequestDate { get; set; }
        public int OtherProviderId { get; set; }
        public string OtherProviderCode { get; set; } = null!;
        public string OtherProviderName { get; set; } = null!;
        public int RequestedQuantity { get; set; }
        /// <summary>Solo para OC confirmadas; nulo en las demás.</summary>
        public int? ReceivedQuantity { get; set; }
        public string StatusName { get; set; } = null!;
    }
}
