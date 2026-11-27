using Aldebaran.Application.Services.Models.Proformas;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace Aldebaran.Infraestructure.Documents.Proformas
{
    /// <summary>
    /// Lee proformas en PDF. Con texto (PdfPig): palabras con posición reconstruidas en filas y celdas.
    /// Escaneado (sin texto): se extrae la imagen de cada página y se lee con el mismo OCR local de las imágenes.
    /// </summary>
    public sealed class PdfProformaReader
    {
        /// <summary>Por debajo de este número de palabras se considera un PDF escaneado (sin texto).</summary>
        private const int MinWords = 10;
        public const string TextSource = "PDF";
        public const string ScannedSource = "PDF escaneado (OCR)";
        private const string UnreadableWarning =
            "No se pudo leer el PDF escaneado. Diligencie la orden manualmente o cargue la proforma en Excel, Word, PDF con texto o JPG.";

        private readonly ImageProformaReader _ocr;

        public PdfProformaReader(ImageProformaReader ocr)
        {
            _ocr = ocr;
        }

        public ProformaDocument Read(Stream content)
        {
            using var pdf = PdfDocument.Open(content);
            var pages = pdf.GetPages().ToList();
            var words = pages
                .SelectMany(p => p.GetWords().Select(w => new PositionedWord(p.Number, w.BoundingBox.Left, p.Height - w.BoundingBox.Top, w.BoundingBox.Width, w.Text)))
                .ToList();
            return words.Count >= MinWords
                ? WordLayoutBuilder.Build(TextSource, words, lineTolerance: 3, cellGap: 12)
                : ReadScanned(pages);
        }

        private ProformaDocument ReadScanned(IReadOnlyList<Page> pages)
        {
            var words = pages.SelectMany(p => PageImages(p).SelectMany(image => _ocr.ReadWords(new MemoryStream(image), p.Number))).ToList();
            if (words.Count < MinWords)
                return new ProformaDocument(ScannedSource, Array.Empty<string>(), Array.Empty<IReadOnlyList<string>>(), UnreadableWarning);
            return ImageProformaReader.Build(ScannedSource, words);
        }

        /// <summary>Imágenes de la página en un formato que lee el OCR: PNG decodificado o, si no se puede, los bytes originales (JPEG).</summary>
        private static IEnumerable<byte[]> PageImages(Page page) =>
            page.GetImages().Select(image => image.TryGetPng(out var png) ? png : image.RawBytes.ToArray());
    }
}
