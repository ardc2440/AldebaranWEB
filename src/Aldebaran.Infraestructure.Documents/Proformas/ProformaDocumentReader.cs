using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;

namespace Aldebaran.Infraestructure.Documents.Proformas
{
    /// <summary>Elige el lector según el formato del archivo. Todo se procesa en el servidor, sin servicios externos.</summary>
    public sealed class ProformaDocumentReader : IProformaDocumentReader
    {
        private readonly ImageProformaReader _imageReader;
        private readonly PdfProformaReader _pdfReader;

        public ProformaDocumentReader() : this(Path.Combine(AppContext.BaseDirectory, "tessdata"))
        {
        }

        public ProformaDocumentReader(string tessdataPath)
        {
            _imageReader = new ImageProformaReader(tessdataPath);
            _pdfReader = new PdfProformaReader(_imageReader);
        }

        public ProformaDocument Read(Stream content, string fileName)
        {
            ArgumentNullException.ThrowIfNull(content);
            // Los lectores necesitan un flujo que permita desplazarse (xls, docx y pdf lo exigen).
            using var buffer = new MemoryStream();
            content.CopyTo(buffer);
            buffer.Position = 0;
            return Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".xls" or ".xlsx" => ExcelProformaReader.Read(buffer),
                ".docx" => WordProformaReader.Read(buffer),
                ".pdf" => _pdfReader.Read(buffer),
                ".jpg" or ".jpeg" => _imageReader.Read(buffer),
                _ => throw new NotSupportedException($"Formato de proforma no admitido: {Path.GetExtension(fileName)}")
            };
        }
    }
}
