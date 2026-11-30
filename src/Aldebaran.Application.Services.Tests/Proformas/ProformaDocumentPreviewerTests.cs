using Aldebaran.Infraestructure.Documents.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>Vista previa HTML de las proformas de muestra en Word y Excel.</summary>
    public class ProformaDocumentPreviewerTests
    {
        private static readonly string Samples = Path.Combine(AppContext.BaseDirectory, "Proformas", "Samples");

        private static string Preview(string fileName)
        {
            using var file = File.OpenRead(Path.Combine(Samples, fileName));
            return new ProformaDocumentPreviewer().ToHtml(file, fileName)!;
        }

        [Theory]
        [InlineData("PROFORMA 2026CMP0914LE.docx")]
        [InlineData("PROFORMA 2026CMP1116LE.docx")]
        [InlineData("PROFORMA 26G0910-1.xlsx")]
        [InlineData("PROFORMA PROL2610.xls")]
        public void GeneraTablaSinCodigoEjecutable(string fileName)
        {
            var html = Preview(fileName);
            Assert.Contains("<table>", html);
            Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Excel97_MuestraLaReferencia()
        {
            Assert.Contains("ML-121", Preview("PROFORMA PROL2610.xls"));
        }

        [Fact]
        public void Word_MuestraContenido()
        {
            var html = Preview("PROFORMA 2026CMP0914LE.docx");
            Assert.Contains("<td", html);
            Assert.True(html.Length > 500);
        }

        [Theory]
        [InlineData("a.pdf", false)]
        [InlineData("a.jpg", false)]
        [InlineData("a.DOCX", true)]
        [InlineData("a.xls", true)]
        [InlineData("a.xlsx", true)]
        public void CanPreview_SoloWordYExcel(string fileName, bool expected) =>
            Assert.Equal(expected, new ProformaDocumentPreviewer().CanPreview(fileName));

        [Fact]
        public void FormatoSinVistaPrevia_DevuelveNull() =>
            Assert.Null(new ProformaDocumentPreviewer().ToHtml(new MemoryStream(), "a.pdf"));
    }
}
