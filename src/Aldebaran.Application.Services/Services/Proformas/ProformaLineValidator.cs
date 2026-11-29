using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// Valida cada línea leída contra los artículos de Aldebaran y le asigna un estado: Identificada, Por revisar,
    /// No encontrada o Bloqueada. La referencia debe cruzar completa (artículo + color); si no, queda Por revisar.
    /// </summary>
    public static class ProformaLineValidator
    {
        public static ProformaValidatedLine Validate(ProformaReadLine line, ProformaCatalogItem? item, IReadOnlyDictionary<string, IReadOnlyList<string>> dictionary)
        {
            ArgumentNullException.ThrowIfNull(line);
            var result = new ProformaValidatedLine { Read = line, Quantity = line.Quantity, UnitCost = line.UnitCost, Status = ProformaLineStatus.Identified };
            result.SourceLines.Add(line.LineNumber);
            result.SourceRows.AddRange(line.SourceRows);
            if (!string.IsNullOrWhiteSpace(line.Note))
                result.Notes.Add(line.Note + ".");

            if (line.AmountCalculated)
                Set(result, ProformaLineStatus.ToReview, "El valor de la línea no se leyó en la proforma; se calculó cantidad × costo: verificar.");
            if (line.Code == null)
                return Set(result, ProformaLineStatus.ToReview, "Línea sin código PROMOS (empaque, cargo u otro): decidir cómo afecta la OC.");
            if (item == null)
                return Set(result, ProformaLineStatus.NotFound, $"El artículo {line.Code} no existe en Aldebaran.");

            result.ItemId = item.ItemId;
            ResolveReference(result, item, dictionary);
            CheckValues(result);
            return result;
        }

        private static void ResolveReference(ProformaValidatedLine result, ProformaCatalogItem item, IReadOnlyDictionary<string, IReadOnlyList<string>> dictionary)
        {
            var matches = ProformaReferenceMatcher.Match(result.Read.ReferenceText, item.References, dictionary);
            if (matches.Count != 1)
            {
                var detail = matches.Count == 0
                    ? $"No se identificó la referencia de \"{result.Read.ReferenceText}\" en el artículo {item.InternalReference}."
                    : $"Varias referencias posibles en {item.InternalReference}: {string.Join(", ", matches.Select(m => m.ReferenceName))}.";
                Set(result, ProformaLineStatus.ToReview, detail);
                return;
            }

            var reference = matches[0];
            result.ReferenceId = reference.ReferenceId;
            result.ReferenceName = reference.ReferenceName;
            if (!item.IsActive || !reference.IsActive)
                Set(result, ProformaLineStatus.Blocked, !item.IsActive ? $"El artículo {item.InternalReference} está inactivo." : $"La referencia {reference.ReferenceName} está inactiva.");
            else if (!reference.IsProviderReference)
                Set(result, ProformaLineStatus.Blocked, $"La referencia {reference.ReferenceName} no está asociada al proveedor: asociarla en el maestro o excluir la línea.");
        }

        private static void CheckValues(ProformaValidatedLine result)
        {
            if (result.Quantity != Math.Floor(result.Quantity))
                Set(result, ProformaLineStatus.ToReview, "La cantidad no es entera.");
            // Costo 0 = bonificación: se resuelve al consolidar (ver ProformaConsolidator).
            if (result.UnitCost < 0)
                Set(result, ProformaLineStatus.ToReview, "El costo unitario es negativo.");
            else if (!PurchaseOrderCostRules.HasValidDecimals(result.UnitCost))
                Set(result, ProformaLineStatus.ToReview, $"El costo unitario tiene más de {PurchaseOrderCostRules.UnitCostDecimals} decimales.");
        }

        /// <summary>Agrega la alerta y conserva el estado más grave (No encontrada &gt; Bloqueada &gt; Por revisar).</summary>
        internal static ProformaValidatedLine Set(ProformaValidatedLine line, ProformaLineStatus status, string note)
        {
            line.Notes.Add(note);
            if (Severity(status) > Severity(line.Status))
                line.Status = status;
            return line;
        }

        private static int Severity(ProformaLineStatus status) => status switch
        {
            ProformaLineStatus.NotFound => 3,
            ProformaLineStatus.Blocked => 2,
            ProformaLineStatus.ToReview => 1,
            _ => 0
        };
    }
}
