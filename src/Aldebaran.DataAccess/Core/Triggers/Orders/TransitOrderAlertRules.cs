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

        /// <summary>Tipo de alarma (alarm_types.NAME, script 11) que se asigna en Alarmas por funcionario.</summary>
        public const string AlarmTypeName = "OC en tránsito por anulación";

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

        /// <summary>
        /// Pendiente por atender de la línea, como en la alarma de OC modificada con pedido afectado: solicitado − en proceso − entregado.
        /// Es lo que libera el pedido al cancelarse o cerrarse (lo que está en proceso ya salió del inventario físico, no del tránsito).
        /// </summary>
        public static int PendingQuantity(int requested, int processed, int delivered) => Math.Max(requested - processed - delivered, 0);

        /// <summary>Lo que libera una modificación: la disminución de la cantidad, sin pasar del pendiente por atender.</summary>
        public static int DecreasedQuantity(int previous, int current, int processed, int delivered) =>
            Math.Min(Math.Max(previous - current, 0), PendingQuantity(previous, processed, delivered));

        /// <summary>
        /// La OC respaldaba el pedido si llega en o antes de la fecha estimada de entrega del pedido (inverso de la alarma de OC modificada,
        /// que avisa a los pedidos con entrega posterior al recibo de la OC). Las OC que llegan después no se ven afectadas.
        /// </summary>
        public static bool SupportsOrder(DateTime purchaseOrderExpectedReceiptDate, DateTime orderEstimatedDeliveryDate) =>
            purchaseOrderExpectedReceiptDate.Date <= orderEstimatedDeliveryDate.Date;

        /// <summary>
        /// Días de vida de la OC el día de la anulación (fecha de creación = día 0). La OC cuenta para la alerta si sus días
        /// no superan el máximo parametrizado (0 o negativo = sin límite): después el proveedor ya no admite cancelarla o modificarla.
        /// </summary>
        public static int PurchaseOrderAgeDays(DateTime purchaseOrderCreationDate, DateTime today) => (today.Date - purchaseOrderCreationDate.Date).Days;

        public static bool WithinModificationWindow(DateTime purchaseOrderCreationDate, DateTime today, int maxAgeDays) =>
            maxAgeDays <= 0 || PurchaseOrderAgeDays(purchaseOrderCreationDate, today) <= maxAgeDays;

        /// <summary>Disponible de la referencia una vez liberada la cantidad (comprometido medido antes de guardar).</summary>
        public static int ResultingAvailable(int physical, int transit, int committedBefore, int released) =>
            physical + transit - (committedBefore - released);
    }
}
