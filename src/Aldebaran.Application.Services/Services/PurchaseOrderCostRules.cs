namespace Aldebaran.Application.Services
{
    /// <summary>
    /// Reglas de costos de la orden de compra (RQM Órdenes de Compra desde Proforma).
    /// </summary>
    public static class PurchaseOrderCostRules
    {
        /// <summary>Decimales con que se guarda el costo unitario (se muestra redondeado a 4).</summary>
        public const int UnitCostDecimals = 8;

        /// <summary>Decimales del valor total de la orden.</summary>
        public const int TotalDecimals = 4;

        /// <summary>Valor de la línea: costo unitario × cantidad solicitada.</summary>
        public static decimal CalculateLineValue(decimal unitCost, int requestedQuantity) =>
            unitCost * requestedQuantity;

        /// <summary>Valor total de la orden: Σ valor de las líneas, redondeado a 4 decimales. No incluye los costos adicionales.</summary>
        public static decimal CalculateTotalValue(IEnumerable<(decimal UnitCost, int RequestedQuantity)> lines) =>
            Math.Round(lines.Sum(l => CalculateLineValue(l.UnitCost, l.RequestedQuantity)), TotalDecimals, MidpointRounding.AwayFromZero);

        /// <summary>
        /// Al modificar una OC sin proforma asociada (creada a mano), el costo unitario mayor a cero solo se exige si el
        /// parámetro AppSettings:RequireUnitCostOnManualPurchaseOrderUpdate está en true. Las OC de proforma siempre lo exigen.
        /// </summary>
        public static bool RequiresPositiveUnitCost(bool requireOnManualUpdate, bool isFromProforma) =>
            requireOnManualUpdate || isFromProforma;

        /// <summary>
        /// Igual, pero el permiso de costo 0 solo cubre las OC creadas antes de la fecha de corte
        /// (AppSettings:ZeroUnitCostAllowedBeforeDate): las OC en tránsito anteriores sin precio. Las creadas desde esa fecha
        /// siempre exigen costo mayor a cero. Sin fecha de corte no hay restricción por fecha.
        /// </summary>
        public static bool RequiresPositiveUnitCost(bool requireOnManualUpdate, bool isFromProforma, DateTime purchaseOrderCreationDate, DateTime? cutoffDate) =>
            RequiresPositiveUnitCost(requireOnManualUpdate, isFromProforma)
            || (cutoffDate.HasValue && purchaseOrderCreationDate.Date >= cutoffDate.Value.Date);

        /// <summary>Costos válidos al guardar: mayores a cero si se exige; si no, se admite cero (nunca negativos).</summary>
        public static bool AllLinesHaveValidUnitCost(IEnumerable<decimal> unitCosts, bool requirePositive) =>
            requirePositive ? AllLinesHaveValidUnitCost(unitCosts) : unitCosts.All(c => c >= 0);

        /// <summary>El costo unitario es obligatorio y debe ser mayor a cero.</summary>
        public static bool IsValidUnitCost(decimal? unitCost) =>
            unitCost.HasValue && unitCost.Value > 0;

        /// <summary>El costo unitario admite como máximo 8 decimales (precisión con que se guarda).</summary>
        public static bool HasValidDecimals(decimal unitCost) =>
            decimal.Round(unitCost, UnitCostDecimals) == unitCost;

        /// <summary>Todas las líneas de la orden deben tener costo unitario válido.</summary>
        public static bool AllLinesHaveValidUnitCost(IEnumerable<decimal> unitCosts) =>
            unitCosts.All(c => IsValidUnitCost(c));
    }
}
