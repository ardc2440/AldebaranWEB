using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// La OC no admite referencias repetidas: las líneas con la misma referencia se unen sumando cantidades y con el
    /// costo promedio ponderado (8 decimales). Si con ese costo el valor difiere del de la proforma, se informa y la
    /// línea queda Por revisar para que el aprobador decida.
    /// Bonificaciones (costo 0): si la referencia también viene con costo, la cantidad se suma y el costo por unidad
    /// se prorratea; si la referencia solo viene como bonificación, la línea queda Por revisar (la OC exige costo &gt; 0).
    /// </summary>
    public static class ProformaConsolidator
    {
        /// <summary>Diferencias menores a este valor se deben solo al redondeo del costo a 8 decimales y se aceptan.</summary>
        public const decimal RoundingTolerance = 0.01m;

        public const string BonusWithoutCost = "Bonificación sin costo en la proforma (la referencia no trae costo por unidad): la OC exige costo mayor que 0.";

        public static IReadOnlyList<ProformaValidatedLine> Consolidate(IReadOnlyList<ProformaValidatedLine> lines)
        {
            ArgumentNullException.ThrowIfNull(lines);
            var result = new List<ProformaValidatedLine>();
            foreach (var group in lines.GroupBy(l => l.ReferenceId ?? -l.Read.LineNumber))
            {
                var items = group.ToList();
                result.Add(items.Count == 1 ? items[0] : Merge(items));
            }
            foreach (var line in result.Where(l => l.UnitCost == 0 && l.Quantity > 0))
                ProformaLineValidator.Set(line, ProformaLineStatus.ToReview, BonusWithoutCost);
            return result.OrderBy(l => l.SourceLines.Min()).ToList();
        }

        private static ProformaValidatedLine Merge(IReadOnlyList<ProformaValidatedLine> items)
        {
            var first = items[0];
            var quantity = items.Sum(i => i.Quantity);
            var amount = items.Sum(i => i.Quantity * i.UnitCost);
            var merged = new ProformaValidatedLine
            {
                Read = first.Read,
                Status = first.Status,
                ItemId = first.ItemId,
                ReferenceId = first.ReferenceId,
                ReferenceName = first.ReferenceName,
                Quantity = quantity,
                UnitCost = quantity == 0 ? 0 : decimal.Round(amount / quantity, PurchaseOrderCostRules.UnitCostDecimals)
            };
            foreach (var item in items)
            {
                merged.SourceLines.AddRange(item.SourceLines);
                merged.SourceRows.AddRange(item.SourceRows);
                foreach (var note in item.Notes.Where(n => !merged.Notes.Contains(n)))
                    ProformaLineValidator.Set(merged, item.Status, note);
            }
            merged.Notes.Insert(0, $"Consolidada de las líneas {string.Join(", ", merged.SourceLines)} de la proforma.");
            var bonus = items.Where(i => i.UnitCost == 0).Sum(i => i.Quantity);
            if (bonus > 0 && merged.UnitCost > 0)
                merged.Notes.Insert(1, $"Incluye {bonus:N0} unidades de bonificación: costo por unidad prorrateado.");
            var difference = merged.Quantity * merged.UnitCost - amount;
            if (Math.Abs(difference) >= RoundingTolerance)
                ProformaLineValidator.Set(merged, ProformaLineStatus.ToReview,
                    $"Con el costo promedio el valor difiere en {difference:0.########} del de la proforma.");
            else if (difference != 0)
                merged.Notes.Add($"Diferencia de {difference:0.########} por redondeo del costo a {PurchaseOrderCostRules.UnitCostDecimals} decimales (aceptada: menor a {RoundingTolerance}).");
            return merged;
        }
    }
}
