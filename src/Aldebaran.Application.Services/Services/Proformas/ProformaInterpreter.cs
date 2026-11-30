using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// Interpreta el documento leído de una proforma: encabezado y líneas de producto. No consulta la base de datos:
    /// recibe los proveedores y los términos de referencia conocidos. La validación contra Aldebaran es posterior.
    /// </summary>
    public static class ProformaInterpreter
    {
        public static ProformaReading Interpret(ProformaDocument document, IReadOnlyList<ProformaProvider> providers, Func<string, bool> isKnownReferenceTerm)
        {
            ArgumentNullException.ThrowIfNull(document);
            var reading = new ProformaReading
            {
                ProviderId = ProformaHeaderRules.DetectProvider(document.TextLines, providers),
                ProformaNumber = ProformaHeaderRules.FindProformaNumber(document.TextLines),
                ProformaDate = ProformaHeaderRules.FindProformaDate(document.TextLines),
                ProformaTotal = ProformaHeaderRules.FindProformaTotal(document.Rows),
                Rows = document.Rows,
                Source = document.Source
            };
            foreach (var line in ReadLines(document.Rows, isKnownReferenceTerm))
            {
                line.LineNumber = reading.Lines.Count + 1;
                reading.Lines.Add(line);
            }
            return reading;
        }

        /// <summary>
        /// Filas que puede haber entre el código (Item No) y la fila de cantidad y precio cuando el código va solo en su celda
        /// y la descripción ocupa varias filas (p. ej. proforma 26TW-413 de Ningbo Topway).
        /// </summary>
        internal const int MaxRowsFromCodeToValues = 8;

        private static IEnumerable<ProformaReadLine> ReadLines(IReadOnlyList<IReadOnlyList<string>> rows, Func<string, bool> isKnownTerm)
        {
            (int Row, System.Text.RegularExpressions.Match Code)? pendingCode = null; // código leído sin cifras, a la espera de su fila de valores
            for (var r = 0; r < rows.Count; r++)
            {
                var firstRow = r;
                var cells = rows[r].ToList();
                var text = string.Join(" | ", cells);
                var values = ProformaLineRules.FindQuantityPrice(text);
                var code = ProformaTextRules.ItemCode.Match(text);

                // Línea partida (celdas combinadas o lectura por OCR): el código está en una fila y las cifras en la siguiente.
                if (values == null && code.Success && r + 1 < rows.Count && !ProformaTextRules.ItemCode.IsMatch(string.Join(" ", rows[r + 1])))
                {
                    var merged = cells.Concat(rows[r + 1]).ToList();
                    var mergedValues = ProformaLineRules.FindQuantityPrice(string.Join(" | ", merged));
                    if (mergedValues != null)
                    {
                        cells = merged;
                        text = string.Join(" | ", cells);
                        values = mergedValues;
                        r++;
                    }
                }
                if (values == null)
                {
                    if (code.Success)
                        pendingCode = (r, code); // el código puede ir solo y las cifras unas filas más abajo
                    continue; // no es línea de producto ni de cargo
                }

                // Cifras sin código: se usa el código pendiente si está a pocas filas (descripción en varias filas entre ambos).
                if (!code.Success && pendingCode != null && r - pendingCode.Value.Row <= MaxRowsFromCodeToValues)
                {
                    code = pendingCode.Value.Code;
                    firstRow = pendingCode.Value.Row;
                }
                pendingCode = null;

                var referenceText = ReferenceText(cells);
                var itemCode = code.Success ? code.Groups[1].Value.ToUpperInvariant() : null;
                var (split, splitCell) = itemCode == null ? (Array.Empty<(string, decimal)>(), null) : SplitByCell(cells, values.Value.Quantity, isKnownTerm);
                if (split.Count > 1)
                {
                    foreach (var (term, quantity) in split)
                    {
                        var part = NewLine(itemCode, term, text, quantity, values.Value.UnitCost, $"Separada de \"{splitCell}\"");
                        part.SourceRows.AddRange(Enumerable.Range(firstRow + 1, r - firstRow + 1));
                        yield return part;
                    }
                    continue;
                }
                var line = NewLine(itemCode, referenceText, text, values.Value.Quantity, values.Value.UnitCost, null, values.Value.Amount);
                line.AmountCalculated = values.Value.AmountCalculated;
                line.SourceRows.AddRange(Enumerable.Range(firstRow + 1, r - firstRow + 1));
                yield return line;
            }
        }

        /// <summary>La primera celda que contenga varias referencias con su cantidad ("GREEN 2k GREY 2K").</summary>
        private static (IReadOnlyList<(string Term, decimal Quantity)> Parts, string? Cell) SplitByCell(IEnumerable<string> cells, decimal quantity, Func<string, bool> isKnownTerm)
        {
            foreach (var cell in cells)
            {
                var parts = ProformaLineRules.SplitMultiReference(cell, quantity, isKnownTerm);
                if (parts.Count > 1)
                    return (parts, cell.Trim());
            }
            return (Array.Empty<(string, decimal)>(), null);
        }

        /// <summary>Texto para buscar la referencia: las celdas sin el código y sin cifras (color, material, descripción).</summary>
        private static string ReferenceText(IEnumerable<string> cells) =>
            string.Join(" ", cells.Select(c => ProformaTextRules.ItemCode.Replace(c, " ").Trim())
                                  .Where(c => c.Any(char.IsLetter)))
                  .Trim();

        private static ProformaReadLine NewLine(string? code, string referenceText, string description, decimal quantity, decimal unitCost, string? note, decimal? amount = null) => new()
        {
            Code = code,
            ReferenceText = referenceText,
            Description = description.Length > 500 ? description[..500] : description,
            Quantity = quantity,
            UnitCost = unitCost,
            Amount = amount ?? quantity * unitCost,
            Note = note
        };
    }
}
