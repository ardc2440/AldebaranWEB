using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>T15b: estado de las líneas que el usuario corrige, total y pareo con el documento.</summary>
    public class ProformaReviewRulesTests
    {
        private static readonly ProformaCatalogReference Blue = new(11, "Azul", true, true);

        private static (ProformaLineStatus Status, string? Note) Evaluate(ProformaCatalogReference? reference, int? qty = 1000, decimal? cost = 0.29m, bool itemActive = true, bool excluded = false) =>
            ProformaLineReviewRules.Evaluate(new ProformaLineReviewInput(reference, itemActive, qty, cost, excluded));

        [Fact]
        public void Identificada_ConReferenciaCantidadYCosto() =>
            Assert.Equal((ProformaLineStatus.Identified, (string?)null), Evaluate(Blue));

        [Fact]
        public void Excluida_SinImportarLosDatos() =>
            Assert.Equal(ProformaLineStatus.Excluded, Evaluate(null, null, null, excluded: true).Status);

        [Theory]
        [InlineData(null, 0.29, "Seleccione la referencia")]
        [InlineData(0, 0.29, "cantidad")]
        [InlineData(1000, 0, "mayor que 0")]
        [InlineData(1000, 0.123456789, "8 decimales")]
        public void PorRevisar_FaltaDatoOEsInvalido(int? qty, double cost, string note)
        {
            var reference = note.StartsWith("Seleccione") ? null : Blue;
            var (status, text) = Evaluate(reference, qty ?? 1000, (decimal)cost);
            Assert.Equal(ProformaLineStatus.ToReview, status);
            Assert.Contains(note, text);
        }

        [Fact]
        public void Bloqueada_ReferenciaInactivaNoAsociadaOArticuloInactivo()
        {
            Assert.Equal(ProformaLineStatus.Blocked, Evaluate(Blue with { IsActive = false }).Status);
            Assert.Equal(ProformaLineStatus.Blocked, Evaluate(Blue with { IsProviderReference = false }).Status);
            Assert.Equal(ProformaLineStatus.Blocked, Evaluate(Blue, itemActive: false).Status);
        }

        [Fact]
        public void Bloqueada_PrevaleceSobrePorRevisar()
        {
            var (status, note) = Evaluate(Blue with { IsActive = false }, 0);
            Assert.Equal(ProformaLineStatus.Blocked, status);
            Assert.Contains("cantidad", note);
        }

        [Fact]
        public void Total_SinExcluidasMasCostosAdicionales() =>
            Assert.Equal(650.5m, ProformaReviewRules.TotalValue(new (string, int?, decimal?)[] { ("I", 1000, 0.5m), ("X", 100, 9m), ("R", null, 1m) }, 150.5m));

        [Theory]
        [InlineData(-1, null, null, "negativos")]
        [InlineData(0, "2026-11-27", "2026-11-20", "anterior")]
        public void Encabezado_Invalido(decimal additional, string? request, string? expected, string error)
        {
            var header = new ProformaReviewHeader
            {
                AdditionalCost = additional,
                RequestDate = request == null ? null : DateTime.Parse(request),
                ExpectedReceiptDate = expected == null ? null : DateTime.Parse(expected)
            };
            Assert.Contains(error, ProformaReviewRules.ValidateHeader(header));
        }

        [Fact]
        public void Encabezado_Valido() =>
            Assert.Null(ProformaReviewRules.ValidateHeader(new ProformaReviewHeader { AdditionalCost = 0, ProformaNumber = "FF2628006" }));

        [Fact]
        public void FilasDeLaLinea_PorTextoLeido_ParaOcAntiguas()
        {
            var rows = new List<IReadOnlyList<string>> { new[] { "ITEM", "COLOR" }, new[] { "SA1125", "MU-357", "BLUE" }, new[] { "4,000", "US$0.35" } };
            Assert.Equal(new[] { 2, 3 }, ProformaReviewRules.FindRows("SA1125 | MU-357 | BLUE | 4,000 | US$0.35", rows));
            Assert.Empty(ProformaReviewRules.FindRows(null, rows));
        }
    }
}
