namespace Aldebaran.Application.Services
{
    /// <summary>
    /// Reglas de costos de la orden de compra (RQM Órdenes de Compra desde Proforma).
    /// </summary>
    public static class PurchaseOrderCostRules
    {
        public const int CostDecimals = 4;

        /// <summary>Valor de la línea: costo unitario × cantidad solicitada.</summary>
        public static decimal CalculateLineValue(decimal unitCost, int requestedQuantity) =>
            unitCost * requestedQuantity;

        /// <summary>Valor total de la orden: Σ valor de las líneas, redondeado a 4 decimales. No incluye los costos adicionales.</summary>
        public static decimal CalculateTotalValue(IEnumerable<(decimal UnitCost, int RequestedQuantity)> lines) =>
            Math.Round(lines.Sum(l => CalculateLineValue(l.UnitCost, l.RequestedQuantity)), CostDecimals, MidpointRounding.AwayFromZero);

        /// <summary>El costo unitario es obligatorio y debe ser mayor a cero.</summary>
        public static bool IsValidUnitCost(decimal? unitCost) =>
            unitCost.HasValue && unitCost.Value > 0;

        /// <summary>El costo unitario admite como máximo 4 decimales.</summary>
        public static bool HasValidDecimals(decimal unitCost) =>
            decimal.Round(unitCost, CostDecimals) == unitCost;

        /// <summary>Todas las líneas de la orden deben tener costo unitario válido.</summary>
        public static bool AllLinesHaveValidUnitCost(IEnumerable<decimal> unitCosts) =>
            unitCosts.All(c => IsValidUnitCost(c));
    }
}
