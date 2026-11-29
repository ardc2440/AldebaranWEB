namespace Aldebaran.Application.Services.TransitOrderAlerts
{
    /// <summary>Alerta para el Tablero: pedido anulado con las referencias que tenían OC en tránsito.</summary>
    public sealed record TransitOrderAlertView(int TransitOrderAlertId, int CustomerOrderId, string OrderNumber, string CustomerName, string AnnulmentType,
                                               string AnnulmentTypeText, DateTime AlertDate, DateTime OrderEstimatedDeliveryDate, IReadOnlyList<TransitOrderAlertReferenceView> References)
    {
        public string ReferencesText => string.Join(", ", References.Select(r => r.ReferenceText));
    }

    public sealed record TransitOrderAlertReferenceView(string ReferenceText, int ReleasedQuantity, int ResultingAvailable, IReadOnlyList<TransitOrderAlertPurchaseOrderView> PurchaseOrders);

    public sealed record TransitOrderAlertPurchaseOrderView(int PurchaseOrderId, string OrderNumber, string ProviderName, DateTime RequestDate, DateTime ExpectedReceiptDate, int TransitQuantity);
}
