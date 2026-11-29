using Aldebaran.Application.Services.Models.Proformas;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Tesseract;

namespace Aldebaran.Infraestructure.Documents.Proformas
{
    /// <summary>
    /// Lee proformas en imagen (JPG) con OCR local (Tesseract, sin servicios externos). Antes del OCR la imagen se
    /// prepara con ImageSharp: escala de grises, tamaño de trabajo, nitidez y umbral (mejora mucho la lectura de escaneados).
    /// </summary>
    public sealed class ImageProformaReader
    {
        private const int WorkingWidth = 1750;
        private const float MinConfidence = 30f;
        private readonly string _tessdataPath;

        public ImageProformaReader(string tessdataPath)
        {
            _tessdataPath = tessdataPath;
        }

        public ProformaDocument Read(Stream content) => Build("Imagen (OCR)", ReadWords(content, 1));

        /// <summary>Arma el documento con las palabras leídas por OCR (de una imagen o de las páginas de un PDF escaneado).</summary>
        public static ProformaDocument Build(string source, IReadOnlyList<PositionedWord> words)
        {
            var scale = WorkingWidth / 1000.0;
            return WordLayoutBuilder.Build(source, words, lineTolerance: 13 * scale, cellGap: 28 * scale);
        }

        /// <summary>Palabras con posición de una imagen, marcadas con el número de página indicado.</summary>
        public IReadOnlyList<PositionedWord> ReadWords(Stream content, int pageNumber)
        {
            var prepared = Prepare(content);
            using var engine = new TesseractEngine(_tessdataPath, "eng", EngineMode.Default);
            using var pix = Pix.LoadFromMemory(prepared);
            using var page = engine.Process(pix, PageSegMode.SingleBlock);
            return ReadWords(page, pageNumber).ToList();
        }

        private static byte[] Prepare(Stream content)
        {
            using var image = Image.Load<Rgba32>(content);
            var width = Math.Min(image.Width, WorkingWidth);
            image.Mutate(x => x.Grayscale().Resize(width, 0).GaussianSharpen(1f).BinaryThreshold(0.6f));
            using var output = new MemoryStream();
            image.Save(output, new PngEncoder());
            return output.ToArray();
        }

        private static IEnumerable<PositionedWord> ReadWords(Page page, int pageNumber)
        {
            using var iterator = page.GetIterator();
            iterator.Begin();
            do
            {
                if (!iterator.TryGetBoundingBox(PageIteratorLevel.Word, out var box))
                    continue;
                var text = iterator.GetText(PageIteratorLevel.Word)?.Trim();
                if (string.IsNullOrEmpty(text) || iterator.GetConfidence(PageIteratorLevel.Word) < MinConfidence)
                    continue;
                yield return new PositionedWord(pageNumber, box.X1, box.Y1, box.Width, text);
            }
            while (iterator.Next(PageIteratorLevel.Word));
        }
    }
}
