using System.Runtime.InteropServices;
using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Infraestructure.Documents.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>Lectura de las proformas de muestra entregadas por PROMOS (todo local, sin servicios externos).</summary>
    public class ProformaDocumentReaderTests
    {
        private static readonly string Samples = Path.Combine(AppContext.BaseDirectory, "Proformas", "Samples");

        private static ProformaDocument Read(string fileName)
        {
            using var file = File.OpenRead(Path.Combine(Samples, fileName));
            return new ProformaDocumentReader().Read(file, fileName);
        }

        private static IReadOnlyList<string> RowWith(ProformaDocument doc, string text) =>
            doc.Rows.FirstOrDefault(r => r.Any(c => c.Contains(text, StringComparison.OrdinalIgnoreCase)))
            ?? throw new Xunit.Sdk.XunitException($"No hay fila con '{text}'");

        [Fact]
        public void Excel97_LeeLineasConValoresExactos()
        {
            var doc = Read("PROFORMA PROL2610.xls");
            Assert.Equal("Excel", doc.Source);
            var row = RowWith(doc, "ML-121");
            Assert.Contains("silver", row);
            Assert.Contains("2000", row);
            Assert.Contains("0.6596", row); // sin ruido binario del double
            Assert.Contains(doc.TextLines, l => l.Contains("PROL2610"));
        }

        [Fact]
        public void ExcelModerno_LeeLaLinea()
        {
            var row = RowWith(Read("PROFORMA 26G0910-1.xlsx"), "MU-496");
            Assert.Contains("Black", row);
        }

        [Fact]
        public void Word_LeeTablasYEncabezado()
        {
            var doc = Read("PROFORMA 2026CMP0914LE.docx");
            Assert.Equal("Word", doc.Source);
            Assert.Contains("GREEN 2k GREY  2K", RowWith(doc, "MU-211-1"));
            Assert.Contains(doc.TextLines, l => l.Contains("2026CMP0914LE"));
        }

        [Fact]
        public void PdfConTexto_ReconstruyeFilas()
        {
            var doc = Read("BND.pdf");
            Assert.Equal("PDF", doc.Source);
            Assert.Null(doc.Warning);
            var line = string.Join(" ", RowWith(doc, "VA-1302 LIGHT GRAY TRAVEL"));
            Assert.Contains("2000", line);
            Assert.Contains("3,200.00", line);
        }

        [Fact]
        public void FormatoNoAdmitido_Falla()
        {
            Assert.Throws<NotSupportedException>(() => new ProformaDocumentReader().Read(new MemoryStream(new byte[] { 1 }), "a.png"));
        }

        /// <summary>El OCR usa las librerías nativas de Tesseract para Windows (servidor de producción y equipos de desarrollo).</summary>
        public sealed class WindowsFactAttribute : FactAttribute
        {
            public WindowsFactAttribute()
            {
                if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                    Skip = "El OCR (Tesseract) solo se ejecuta en Windows.";
            }
        }

        [WindowsFact]
        public void Imagen_LeeConOcr()
        {
            var doc = Read("formato1.jpg");
            Assert.Equal("Imagen (OCR)", doc.Source);
            Assert.Contains("BLUE", string.Join(" ", RowWith(doc, "MU-357")));
        }

        [WindowsFact]
        public void PdfEscaneado_LeeConOcr()
        {
            var doc = Read("formato1 escaneado.pdf");
            Assert.Equal("PDF escaneado (OCR)", doc.Source);
            Assert.Null(doc.Warning);
            Assert.Contains("BLUE", string.Join(" ", RowWith(doc, "MU-357")));
        }

        [WindowsFact]
        public void PdfEscaneadoDeVariasLineas_ReconstruyeFilas()
        {
            var doc = Read("BND escaneado.pdf");
            Assert.Equal("PDF escaneado (OCR)", doc.Source);
            Assert.Contains("2000", string.Join(" ", RowWith(doc, "VA-1302")));
        }
    }
}
