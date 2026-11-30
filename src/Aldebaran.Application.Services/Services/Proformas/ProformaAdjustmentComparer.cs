namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Tipo de variación entre la OC en tránsito y la proforma modificada.</summary>
    public enum ProformaVariationType
    {
        /// <summary>A: referencia que trae la proforma y no está en la OC.</summary>
        Added = 'A',
        /// <summary>R: referencia de la OC que ya no trae la proforma.</summary>
        Removed = 'R',
        /// <summary>Q: cambia la cantidad solicitada.</summary>
        Quantity = 'Q',
        /// <summary>C: cambia el costo unitario.</summary>
        UnitCost = 'C',
        /// <summary>X: cambian los costos adicionales.</summary>
        AdditionalCost = 'X',
        /// <summary>K: referencia de una OC manual que no trae la proforma y se conserva sin cambios (informativa, no cambia la OC).</summary>
        Kept = 'K'
    }

    /// <summary>Línea a comparar (de la OC o de la proforma): referencia, cantidad y costo unitario.</summary>
    public sealed record ProformaComparableLine(int ReferenceId, int Quantity, decimal UnitCost);

    /// <summary>Una variación detectada.</summary>
    public sealed record ProformaVariation(ProformaVariationType Type, int? ReferenceId, int? PreviousQuantity, int? NewQuantity, decimal? PreviousValue, decimal? NewValue)
    {
        public string Label => Type switch
        {
            ProformaVariationType.Added => "Referencia agregada",
            ProformaVariationType.Removed => "Referencia retirada",
            ProformaVariationType.Quantity => "Cambio de cantidad",
            ProformaVariationType.UnitCost => "Cambio de costo unitario",
            ProformaVariationType.Kept => "No viene en la proforma: se conserva",
            _ => "Cambio de costos adicionales"
        };
    }

    /// <summary>
    /// Compara la OC en tránsito con la proforma modificada (sus líneas identificadas): referencias agregadas o
    /// retiradas, cambios de cantidad y de costo unitario, y de costos adicionales. Sin variaciones = la proforma no cambia la OC.
    /// </summary>
    public static class ProformaAdjustmentComparer
    {
        /// <param name="keepMissing">
        /// OC creada a mano: las referencias de la OC que no trae la proforma se conservan (variación informativa K) salvo que el
        /// usuario decida retirarlas (<paramref name="removedReferenceIds"/>). En una OC creada desde la proforma se retiran.
        /// </param>
        public static IReadOnlyList<ProformaVariation> Compare(IReadOnlyList<ProformaComparableLine> purchaseOrder, IReadOnlyList<ProformaComparableLine> proforma,
                                                               decimal previousAdditionalCost, decimal newAdditionalCost,
                                                               bool keepMissing = false, IReadOnlyCollection<int>? removedReferenceIds = null)
        {
            ArgumentNullException.ThrowIfNull(purchaseOrder);
            ArgumentNullException.ThrowIfNull(proforma);
            var before = purchaseOrder.ToDictionary(l => l.ReferenceId);
            var after = proforma.ToDictionary(l => l.ReferenceId);
            var result = new List<ProformaVariation>();

            foreach (var line in proforma.Where(l => !before.ContainsKey(l.ReferenceId)))
                result.Add(new ProformaVariation(ProformaVariationType.Added, line.ReferenceId, null, line.Quantity, null, line.UnitCost));
            foreach (var line in purchaseOrder.Where(l => !after.ContainsKey(l.ReferenceId)))
            {
                var kept = keepMissing && removedReferenceIds?.Contains(line.ReferenceId) != true;
                result.Add(new ProformaVariation(kept ? ProformaVariationType.Kept : ProformaVariationType.Removed, line.ReferenceId, line.Quantity, null, line.UnitCost, null));
            }
            foreach (var line in proforma.Where(l => before.ContainsKey(l.ReferenceId)))
            {
                var old = before[line.ReferenceId];
                if (old.Quantity != line.Quantity)
                    result.Add(new ProformaVariation(ProformaVariationType.Quantity, line.ReferenceId, old.Quantity, line.Quantity, null, null));
                if (old.UnitCost != line.UnitCost)
                    result.Add(new ProformaVariation(ProformaVariationType.UnitCost, line.ReferenceId, null, null, old.UnitCost, line.UnitCost));
            }
            if (previousAdditionalCost != newAdditionalCost)
                result.Add(new ProformaVariation(ProformaVariationType.AdditionalCost, null, null, null, previousAdditionalCost, newAdditionalCost));
            return result;
        }

        /// <summary>Variaciones que cambian la OC (sin las informativas de referencias que se conservan).</summary>
        public static IReadOnlyList<ProformaVariation> Changes(IEnumerable<ProformaVariation> variations) =>
            variations.Where(v => v.Type != ProformaVariationType.Kept).ToList();
    }
}
