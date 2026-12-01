using Aldebaran.Application.Services;
using Xunit;

namespace Aldebaran.Application.Services.Tests
{
    /// <summary>Parámetro RequireUnitCostOnManualPurchaseOrderUpdate: costo 0 al modificar OC sin proforma.</summary>
    public class PurchaseOrderManualUnitCostTests
    {
        [Theory]
        [InlineData(true, false, true)]   // parámetro en true: exige > 0 (comportamiento anterior)
        [InlineData(false, false, false)] // parámetro en false y OC manual: admite 0
        [InlineData(false, true, true)]   // OC de proforma: siempre exige > 0
        [InlineData(true, true, true)]
        public void RequiresPositiveUnitCost(bool parameter, bool fromProforma, bool expected) =>
            Assert.Equal(expected, PurchaseOrderCostRules.RequiresPositiveUnitCost(parameter, fromProforma));

        [Theory]
        [InlineData("2026-11-30", false)] // anterior al corte, manual, parámetro false: admite 0
        [InlineData("2026-12-01", true)]  // creada el día del corte: exige
        [InlineData("2026-12-15", true)]
        public void FechaDeCorte(string created, bool expected) =>
            Assert.Equal(expected, PurchaseOrderCostRules.RequiresPositiveUnitCost(false, false, DateTime.Parse(created).AddHours(10), new DateTime(2026, 12, 1)));

        [Fact]
        public void SinFechaDeCorte_SoloParametro() =>
            Assert.False(PurchaseOrderCostRules.RequiresPositiveUnitCost(false, false, new DateTime(2027, 1, 1), null));

        [Fact]
        public void SinExigir_AdmiteCeroPeroNoNegativos()
        {
            Assert.True(PurchaseOrderCostRules.AllLinesHaveValidUnitCost(new[] { 0m, 1.5m }, requirePositive: false));
            Assert.False(PurchaseOrderCostRules.AllLinesHaveValidUnitCost(new[] { -0.01m }, requirePositive: false));
            Assert.False(PurchaseOrderCostRules.AllLinesHaveValidUnitCost(new[] { 0m, 1.5m }, requirePositive: true));
        }
    }
}
