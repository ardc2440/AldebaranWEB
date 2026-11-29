using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// Alertas del encabezado: proveedor, número y fecha leídos; proforma ya cargada; y diferencia entre el total
    /// leído de la proforma (se conserva tal cual) y el calculado: Σ cantidad × costo unitario + costos adicionales.
    /// </summary>
    public static class ProformaHeaderValidator
    {
        public static IReadOnlyList<string> Validate(ProformaReading reading, IEnumerable<ProformaValidatedLine> lines, bool isDuplicate, decimal additionalCost = 0)
        {
            ArgumentNullException.ThrowIfNull(reading);
            var alerts = new List<string>();
            if (reading.ProviderId == null)
                alerts.Add("No se identificó el proveedor: seleccionarlo.");
            if (string.IsNullOrWhiteSpace(reading.ProformaNumber))
                alerts.Add("No se encontró el número de la proforma: ingresarlo.");
            if (reading.ProformaDate == null)
                alerts.Add("No se encontró la fecha de la proforma: ingresarla.");
            if (isDuplicate)
                alerts.Add($"La proforma {reading.ProformaNumber} de este proveedor ya fue cargada.");

            if (additionalCost < 0)
                alerts.Add("Los costos adicionales no pueden ser negativos.");
            var calculated = CalculatedTotal(lines, additionalCost);
            if (reading.ProformaTotal == null)
                alerts.Add("No se encontró el total de la proforma: verificar contra el documento.");
            else if (reading.ProformaTotal.Value != calculated)
                alerts.Add($"El total de la proforma ({reading.ProformaTotal.Value:N2}) difiere del calculado con las líneas y costos adicionales ({calculated:N2}) en {reading.ProformaTotal.Value - calculated:N2}.");
            return alerts;
        }

        /// <summary>Σ cantidad × costo unitario de las líneas que pasan a la OC (sin las excluidas) + costos adicionales.</summary>
        public static decimal CalculatedTotal(IEnumerable<ProformaValidatedLine> lines, decimal additionalCost = 0) =>
            decimal.Round(lines.Where(l => l.Status != ProformaLineStatus.Excluded).Sum(l => l.Quantity * l.UnitCost) + additionalCost, PurchaseOrderCostRules.TotalDecimals);
    }
}
