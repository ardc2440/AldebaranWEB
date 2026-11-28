namespace Aldebaran.Application.Services.Models.Reports
{
    /// <summary>Orden de compra de la referencia hecha a otro proveedor (Opción B del reporte).</summary>
    public sealed record ProviderReferenceOtherPurchase(
        int PurchaseOrderId,
        string OrderNumber,
        DateTime RequestDate,
        int OtherProviderId,
        string OtherProviderCode,
        string OtherProviderName,
        int RequestedQuantity,
        int? ReceivedQuantity,
        string StatusName);
}
