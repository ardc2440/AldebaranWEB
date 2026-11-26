using Aldebaran.Application.Services.Models.Proformas;
using DocumentFormat.OpenXml.Packaging;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace Aldebaran.Infraestructure.Documents.Proformas
{
    /// <summary>Lee proformas en Word (.docx) con OpenXML: párrafos como texto y tablas como filas de celdas.</summary>
    public static class WordProformaReader
    {
        public static ProformaDocument Read(Stream content)
        {
            using var document = WordprocessingDocument.Open(content, false);
            var body = document.MainDocumentPart?.Document.Body
                       ?? throw new InvalidDataException("El documento de Word no tiene contenido.");
            var text = body.Elements<W.Paragraph>().Select(p => p.InnerText.Trim()).Where(t => t.Length > 0).ToList();
            var rows = new List<IReadOnlyList<string>>();
            foreach (var row in body.Descendants<W.TableRow>())
            {
                var cells = row.Elements<W.TableCell>()
                    .Select(c => string.Join(" ", c.Elements<W.Paragraph>().Select(p => p.InnerText.Trim())).Trim())
                    .Where(c => c.Length > 0).ToList();
                if (cells.Count > 0)
                    rows.Add(cells);
            }
            text.AddRange(rows.Select(r => string.Join(" | ", r)));
            return new ProformaDocument("Word", text, rows);
        }
    }
}
