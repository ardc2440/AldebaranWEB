using Aldebaran.Application.Services.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    public class ProformaFileRulesTests
    {
        private static readonly byte[] PdfHeader = { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34 };
        private static readonly byte[] ZipHeader = { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x06, 0x00 };
        private static readonly byte[] OleHeader = { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };
        private static readonly byte[] JpgHeader = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46 };

        [Theory]
        [InlineData("BND.pdf", true)]
        [InlineData("PROFORMA.XLSX", true)]
        [InlineData("proforma.xls", true)]
        [InlineData("proforma.docx", true)]
        [InlineData("foto.jpeg", true)]
        [InlineData("foto.png", false)]
        [InlineData("proforma.doc", false)]
        [InlineData("sin_extension", false)]
        [InlineData(null, false)]
        public void Extension_SoloFormatosAdmitidos(string? fileName, bool expected) =>
            Assert.Equal(expected, ProformaFileRules.IsAllowedExtension(fileName));

        [Fact]
        public void Firma_CorrespondeALaExtension()
        {
            Assert.True(ProformaFileRules.HasValidSignature("a.pdf", PdfHeader));
            Assert.True(ProformaFileRules.HasValidSignature("a.xlsx", ZipHeader));
            Assert.True(ProformaFileRules.HasValidSignature("a.docx", ZipHeader));
            Assert.True(ProformaFileRules.HasValidSignature("a.xls", OleHeader));
            Assert.True(ProformaFileRules.HasValidSignature("a.jpg", JpgHeader));
        }

        [Fact]
        public void Firma_NoCorrespondeALaExtension_SeRechaza()
        {
            Assert.False(ProformaFileRules.HasValidSignature("a.pdf", ZipHeader));
            Assert.NotNull(ProformaFileRules.Validate("ejecutable.pdf", 100, new byte[] { 0x4D, 0x5A, 0x90, 0x00 }));
        }

        [Fact]
        public void Tamano_VacioOMayorAlLimite_SeRechaza()
        {
            Assert.NotNull(ProformaFileRules.Validate("a.pdf", 0, PdfHeader));
            Assert.NotNull(ProformaFileRules.Validate("a.pdf", ProformaFileRules.MaxBytes + 1, PdfHeader));
            Assert.Null(ProformaFileRules.Validate("a.pdf", ProformaFileRules.MaxBytes, PdfHeader));
        }

        [Fact]
        public void NombreGuardado_NoUsaElNombreOriginal()
        {
            var name = ProformaFileRules.BuildStoredFileName(@"..\..\PROFORMA 26G0910-1.XLSX", new DateTime(2026, 11, 25, 10, 0, 0));
            Assert.StartsWith("P20261125100000000_", name);
            Assert.EndsWith(".xlsx", name);
            Assert.DoesNotContain("..", name);
            Assert.DoesNotContain(" ", name);
        }
    }
}
