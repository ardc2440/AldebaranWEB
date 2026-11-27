using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// La OC no admite referencias repetidas: las líneas con la misma referencia se unen sumando cantidades y con el
    /// costo promedio ponderado (8 decimales). Si con ese costo el valor difiere del de la proforma, se informa y la
    /// línea queda Por revisar para que el aprobador decida.
    /// </summary>
    public static class ProformaConsolidator
    {
        public static IReadOnlyList<ProformaValidatedLine> Consolidate(IReadOnlyList<ProformaValidatedLine> lines)
        {
            ArgumentNullException.ThrowIfNull(lines);
            var result = new List<ProformaValidatedLine>();
            foreach (var group in lines.GroupBy(l => l.ReferenceId ?? -l.Read.LineNumber))
            {
                var items = group.ToList();
                result.Add(items.Count == 1 ? items[0] : Merge(items));
            }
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
                foreach (var note in item.Notes.Where(n => !merged.Notes.Contains(n)))
                    ProformaLineValidator.Set(merged, item.Status, note);
            }
            merged.Notes.Insert(0, $"Consolidada de las líneas {string.Join(", ", merged.SourceLines)} de la proforma.");
            var difference = merged.Quantity * merged.UnitCost - amount;
            if (difference != 0)
                ProformaLineValidator.Set(merged, ProformaLineStatus.ToReview,
                    $"Con el costo promedio el valor difiere en {difference:0.########} del de la proforma por redondeo a {PurchaseOrderCostRules.UnitCostDecimals} decimales.");
            return merged;
        }
    }
}
