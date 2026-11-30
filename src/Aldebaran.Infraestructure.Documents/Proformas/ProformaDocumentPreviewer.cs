using System.Globalization;
using System.Net;
using System.Text;
using Aldebaran.Application.Services.Proformas;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using A = DocumentFormat.OpenXml.Drawing;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace Aldebaran.Infraestructure.Documents.Proformas
{
    /// <summary>
    /// Vista previa HTML de proformas en Word y Excel. Fiel al contenido (texto, tablas, celdas combinadas e imágenes),
    /// no idéntica al diseño (fuentes, márgenes, saltos de página). Para ver el diseño exacto se abre el archivo original.
    /// </summary>
    public sealed class ProformaDocumentPreviewer : IProformaDocumentPreviewer
    {
        /// <summary>Límites para que un archivo grande no bloquee la página.</summary>
        internal const int MaxRows = 400;
        internal const int MaxColumns = 40;
        internal const int MaxImageBytes = 3 * 1024 * 1024;

        public bool CanPreview(string fileName) => Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant() is ".docx" or ".xls" or ".xlsx";

        public string? ToHtml(Stream content, string fileName)
        {
            ArgumentNullException.ThrowIfNull(content);
            if (!CanPreview(fileName))
                return null;
            using var buffer = new MemoryStream();
            content.CopyTo(buffer);
            buffer.Position = 0;
            return Path.GetExtension(fileName).ToLowerInvariant() == ".docx" ? Word(buffer) : Excel(buffer);
        }

        private static string Encode(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

        private static string Image(byte[] data, string? contentType)
        {
            var mime = (contentType ?? string.Empty).ToLowerInvariant();
            if (!mime.StartsWith("image/") || mime.Contains("svg") || data.Length == 0 || data.Length > MaxImageBytes)
                return string.Empty; // solo imágenes rasterizadas (sin SVG, que puede llevar código)
            return $"<img src=\"data:{mime};base64,{Convert.ToBase64String(data)}\" alt=\"\" />";
        }

        // ---------------- Word ----------------
        private static string Word(Stream content)
        {
            using var document = WordprocessingDocument.Open(content, false);
            var main = document.MainDocumentPart;
            var body = main?.Document.Body;
            if (main == null || body == null)
                return "<p>El documento de Word no tiene contenido.</p>";
            var html = new StringBuilder("<div class=\"proforma-preview proforma-preview-word\">");
            foreach (var element in body.ChildElements)
                WordBlock(element, main, html);
            return html.Append("</div>").ToString();
        }

        private static void WordBlock(OpenXmlElement element, MainDocumentPart main, StringBuilder html)
        {
            switch (element)
            {
                case W.Paragraph paragraph:
                    html.Append("<p>").Append(WordParagraph(paragraph, main)).Append("</p>");
                    break;
                case W.Table table:
                    WordTable(table, main, html);
                    break;
                case W.SdtBlock sdt:
                    foreach (var child in sdt.SdtContentBlock?.ChildElements ?? Enumerable.Empty<OpenXmlElement>())
                        WordBlock(child, main, html);
                    break;
            }
        }

        private static string WordParagraph(W.Paragraph paragraph, MainDocumentPart main)
        {
            var html = new StringBuilder();
            foreach (var run in paragraph.Descendants<W.Run>())
            {
                var bold = run.RunProperties?.Bold != null && run.RunProperties.Bold.Val?.Value != false;
                var text = new StringBuilder();
                foreach (var child in run.ChildElements)
                {
                    switch (child)
                    {
                        case W.Text t: text.Append(Encode(t.Text)); break;
                        case W.TabChar: text.Append("&emsp;"); break;
                        case W.Break: text.Append("<br />"); break;
                    }
                }
                if (text.Length > 0)
                    html.Append(bold ? $"<b>{text}</b>" : text.ToString());
                foreach (var blip in run.Descendants<A.Blip>())
                {
                    var id = blip.Embed?.Value;
                    if (id != null && main.TryGetPartById(id, out var part) && part is ImagePart image)
                    {
                        using var stream = image.GetStream();
                        using var bytes = new MemoryStream();
                        stream.CopyTo(bytes);
                        html.Append(Image(bytes.ToArray(), image.ContentType));
                    }
                }
            }
            return html.ToString();
        }

        private static void WordTable(W.Table table, MainDocumentPart main, StringBuilder html)
        {
            // Posición de cada celda en la cuadrícula (gridSpan) para unir verticalmente (vMerge) las celdas de la misma columna.
            var rows = table.Elements<W.TableRow>().Take(MaxRows)
                .Select(r =>
                {
                    var col = 0;
                    return r.Elements<W.TableCell>().Select(c =>
                    {
                        var props = c.TableCellProperties;
                        var span = Math.Max(1, props?.GridSpan?.Val?.Value ?? 1);
                        var merge = props?.VerticalMerge;
                        var state = merge == null ? 0 : merge.Val?.Value == W.MergedCellValues.Restart ? 1 : 2; // 0 normal, 1 inicia, 2 continúa
                        var cell = (Cell: c, Column: col, Span: span, State: state);
                        col += span;
                        return cell;
                    }).ToList();
                }).ToList();

            html.Append("<table>");
            for (var r = 0; r < rows.Count; r++)
            {
                html.Append("<tr>");
                foreach (var (cell, column, span, state) in rows[r])
                {
                    if (state == 2)
                        continue; // parte de una celda unida verticalmente
                    var rowSpan = 1;
                    if (state == 1)
                        while (r + rowSpan < rows.Count && rows[r + rowSpan].Any(c => c.Column == column && c.State == 2))
                            rowSpan++;
                    html.Append("<td")
                        .Append(span > 1 ? $" colspan=\"{span}\"" : string.Empty)
                        .Append(rowSpan > 1 ? $" rowspan=\"{rowSpan}\"" : string.Empty)
                        .Append('>');
                    foreach (var child in cell.ChildElements)
                        WordBlock(child, main, html);
                    html.Append("</td>");
                }
                html.Append("</tr>");
            }
            html.Append("</table>");
        }

        // ---------------- Excel ----------------
        private static string Excel(Stream content)
        {
            using var workbook = WorkbookFactory.Create(content);
            var formatter = new DataFormatter(CultureInfo.GetCultureInfo("es-CO"));
            var evaluator = workbook.GetCreationHelper().CreateFormulaEvaluator();
            var html = new StringBuilder("<div class=\"proforma-preview proforma-preview-excel\">");
            for (var s = 0; s < workbook.NumberOfSheets; s++)
            {
                if (workbook.IsSheetHidden(s) || workbook.IsSheetVeryHidden(s))
                    continue;
                var sheet = workbook.GetSheetAt(s);
                if (workbook.NumberOfSheets > 1)
                    html.Append("<h4>").Append(Encode(sheet.SheetName)).Append("</h4>");
                ExcelSheet(sheet, formatter, evaluator, html);
            }
            return html.Append("</div>").ToString();
        }

        private static void ExcelSheet(ISheet sheet, DataFormatter formatter, IFormulaEvaluator evaluator, StringBuilder html)
        {
            var lastRow = Math.Min(sheet.LastRowNum, sheet.FirstRowNum + MaxRows - 1);
            var lastColumn = 0;
            for (var r = sheet.FirstRowNum; r <= lastRow; r++)
                lastColumn = Math.Max(lastColumn, sheet.GetRow(r)?.LastCellNum ?? 0);
            lastColumn = Math.Min(lastColumn, MaxColumns);

            // Celdas combinadas: la superior izquierda lleva rowspan/colspan; las demás no se pintan.
            var spans = new Dictionary<(int, int), (int Rows, int Columns)>();
            var covered = new HashSet<(int, int)>();
            for (var i = 0; i < sheet.NumMergedRegions; i++)
            {
                var region = sheet.GetMergedRegion(i);
                spans[(region.FirstRow, region.FirstColumn)] = (region.LastRow - region.FirstRow + 1, region.LastColumn - region.FirstColumn + 1);
                for (var r = region.FirstRow; r <= region.LastRow; r++)
                    for (var c = region.FirstColumn; c <= region.LastColumn; c++)
                        if (r != region.FirstRow || c != region.FirstColumn)
                            covered.Add((r, c));
            }

            var images = ExcelImages(sheet);
            html.Append("<table>");
            for (var r = sheet.FirstRowNum; r <= lastRow; r++)
            {
                var row = sheet.GetRow(r);
                html.Append("<tr>");
                for (var c = 0; c < lastColumn; c++)
                {
                    if (covered.Contains((r, c)))
                        continue;
                    html.Append("<td");
                    if (spans.TryGetValue((r, c), out var span))
                        html.Append(span.Rows > 1 ? $" rowspan=\"{span.Rows}\"" : string.Empty).Append(span.Columns > 1 ? $" colspan=\"{span.Columns}\"" : string.Empty);
                    html.Append('>');
                    var cell = row?.GetCell(c);
                    if (cell != null)
                        html.Append(Encode(CellText(cell, formatter, evaluator)));
                    if (images.TryGetValue((r, c), out var pictures))
                        foreach (var picture in pictures)
                            html.Append(picture);
                    html.Append("</td>");
                }
                html.Append("</tr>");
            }
            html.Append("</table>");
            if (sheet.LastRowNum > lastRow)
                html.Append("<p><i>Vista previa limitada a las primeras ").Append(MaxRows).Append(" filas. Abra el original para ver todo el documento.</i></p>");
        }

        private static string CellText(ICell cell, DataFormatter formatter, IFormulaEvaluator evaluator)
        {
            try
            {
                return formatter.FormatCellValue(cell, evaluator);
            }
            catch (Exception)
            {
                try { return cell.ToString() ?? string.Empty; } catch (Exception) { return string.Empty; }
            }
        }

        /// <summary>Imágenes ancladas a cada celda (esquina superior izquierda del dibujo).</summary>
        private static Dictionary<(int, int), List<string>> ExcelImages(ISheet sheet)
        {
            var result = new Dictionary<(int, int), List<string>>();
            IEnumerable<IPicture> pictures;
            try
            {
                pictures = sheet switch
                {
                    XSSFSheet x => (x.GetDrawingPatriarch() as XSSFDrawing)?.GetShapes().OfType<IPicture>() ?? Enumerable.Empty<IPicture>(),
                    HSSFSheet h => (h.DrawingPatriarch as HSSFPatriarch)?.Children.OfType<IPicture>() ?? Enumerable.Empty<IPicture>(),
                    _ => Enumerable.Empty<IPicture>()
                };
                foreach (var picture in pictures.ToList())
                {
                    var anchor = picture.ClientAnchor;
                    var data = picture.PictureData;
                    if (anchor == null || data?.Data == null)
                        continue;
                    var key = (anchor.Row1, (int)anchor.Col1);
                    if (!result.TryGetValue(key, out var list))
                        result[key] = list = new List<string>();
                    list.Add(Image(data.Data, data.MimeType));
                }
            }
            catch (Exception)
            {
                // Dibujos que NPOI no puede leer: la vista previa sigue sin imágenes.
            }
            return result;
        }
    }
}
