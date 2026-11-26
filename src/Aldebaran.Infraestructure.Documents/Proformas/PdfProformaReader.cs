using Aldebaran.Application.Services.Models.Proformas;
using UglyToad.PdfPig;

namespace Aldebaran.Infraestructure.Documents.Proformas
{
    /// <summary>Lee proformas en PDF con texto (PdfPig): palabras con posición reconstruidas en filas y celdas.</summary>
    public static class PdfProformaReader
    {
        /// <summary>Por debajo de este número de palabras se considera un PDF escaneado (sin texto).</summary>
        private const int MinWords = 10;

        public static ProformaDocument Read(Stream content)
        {
            using var pdf = PdfDocument.Open(content);
            var words = pdf.GetPages()
                .SelectMany(p => p.GetWords().Select(w => new PositionedWord(p.Number, w.BoundingBox.Left, p.Height - w.BoundingBox.Top, w.BoundingBox.Width, w.Text)))
                .ToList();
            if (words.Count < MinWords)
                return new ProformaDocument("PDF", Array.Empty<string>(), Array.Empty<IReadOnlyList<string>>(),
                    "El PDF no tiene texto (es una imagen escaneada). Diligencie la orden manualmente o cargue la proforma en Excel, Word, PDF con texto o JPG.");
            return WordLayoutBuilder.Build("PDF", words, lineTolerance: 3, cellGap: 12);
        }
    }
}
