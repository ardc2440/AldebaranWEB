namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Reglas de la revisión de una OC temporal (encabezado, total y pareo con el documento).</summary>
    public static class ProformaReviewRules
    {
        public const int ProformaNumberMaxLength = 20;

        public static string? ValidateHeader(Models.Proformas.ProformaReviewHeader header)
        {
            if (header.AdditionalCost < 0)
                return "Los costos adicionales no pueden ser negativos.";
            if (header.ProformaNumber?.Trim().Length > ProformaNumberMaxLength)
                return $"El número de proforma admite máximo {ProformaNumberMaxLength} caracteres.";
            if (header.RequestDate != null && header.ExpectedReceiptDate != null && header.ExpectedReceiptDate < header.RequestDate)
                return "La fecha esperada de recepción no puede ser anterior a la fecha de solicitud.";
            return null;
        }

        /// <summary>Σ cantidad × costo de las líneas no excluidas + costos adicionales (4 decimales).</summary>
        public static decimal TotalValue(IEnumerable<(string LineStatus, int? Quantity, decimal? UnitCost)> lines, decimal additionalCost) =>
            decimal.Round(lines.Where(l => l.LineStatus != "X").Sum(l => (l.Quantity ?? 0) * (l.UnitCost ?? 0)) + additionalCost, PurchaseOrderCostRules.TotalDecimals);

        /// <summary>Filas (base 1) cuyo texto forma parte del texto leído de la línea (OC temporales cargadas antes de guardar SOURCE_ROWS).</summary>
        public static IReadOnlyList<int> FindRows(string? description, IReadOnlyList<IReadOnlyList<string>> rows)
        {
            if (string.IsNullOrWhiteSpace(description))
                return Array.Empty<int>();
            return rows.Select((cells, i) => (Text: string.Join(" | ", cells), Row: i + 1))
                       .Where(r => r.Text.Length > 0 && description.Contains(r.Text, StringComparison.Ordinal))
                       .Select(r => r.Row)
                       .ToList();
        }
    }
}
