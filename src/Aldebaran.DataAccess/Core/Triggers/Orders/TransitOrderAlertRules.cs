namespace Aldebaran.DataAccess.Core.Triggers.Orders
{
    /// <summary>
    /// Reglas de la alerta de OC en tránsito por pedidos anulados (sin acceso a datos, probadas aparte).
    /// Disponible = bodega local + zona franca + tránsito − comprometido (reservado + pedido), como en el inventario del artículo.
    /// </summary>
    public static class TransitOrderAlertRules
    {
        public const string Cancellation = "C";
        public const string Closure = "X";
        public const string Decrease = "D";

        /// <summary>Estados del pedido (STATUS_ORDER, documento P) que anulan lo pendiente.</summary>
        public const short ClosedOrderStatus = 5;
        public const short CancelledOrderStatus = 6;

        /// <summary>OC en tránsito: estado Pendiente (aún no ha llegado).</summary>
        public const short PendingPurchaseOrderStatus = 1;

        /// <summary>Tipo de anulación según el nuevo estado del pedido; null si el estado no anula.</summary>
        public static string? AnnulmentTypeForStatus(short statusOrder) => statusOrder switch
        {
            CancelledOrderStatus => Cancellation,
            ClosedOrderStatus => Closure,
            _ => null
        };

        /// <summary>Lo que el pedido deja de comprometer al cancelarse o cerrarse: lo solicitado que no se ha entregado.</summary>
        public static int PendingQuantity(int requested, int delivered) => Math.Max(requested - delivered, 0);

        /// <summary>Lo que libera una modificación: la disminución de la cantidad (un aumento no libera nada).</summary>
        public static int DecreasedQuantity(int previous, int current) => Math.Max(previous - current, 0);

        /// <summary>Disponible de la referencia una vez liberada la cantidad (comprometido medido antes de guardar).</summary>
        public static int ResultingAvailable(int physical, int transit, int committedBefore, int released) =>
            physical + transit - (committedBefore - released);
    }
}
