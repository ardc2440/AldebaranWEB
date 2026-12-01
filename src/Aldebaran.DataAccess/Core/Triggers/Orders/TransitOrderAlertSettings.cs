namespace Aldebaran.DataAccess.Core.Triggers.Orders
{
    /// <summary>
    /// Parámetro AppSettings:TransitOrderAlertMaxPurchaseOrderAgeDays. La alerta de OC en tránsito por pedidos cancelados,
    /// cerrados o modificados solo es útil mientras el proveedor admite cancelar o modificar la OC: se tienen en cuenta las OC
    /// con a lo sumo ese número de días desde su creación. 0 o negativo = sin límite.
    /// </summary>
    public sealed class TransitOrderAlertSettings
    {
        public int MaxPurchaseOrderAgeDays { get; set; } = 12;
    }
}
