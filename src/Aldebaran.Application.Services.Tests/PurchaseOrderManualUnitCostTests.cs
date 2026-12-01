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

        [Fact]
        public void SinExigir_AdmiteCeroPeroNoNegativos()
        {
            Assert.True(PurchaseOrderCostRules.AllLinesHaveValidUnitCost(new[] { 0m, 1.5m }, requirePositive: false));
            Assert.False(PurchaseOrderCostRules.AllLinesHaveValidUnitCost(new[] { -0.01m }, requirePositive: false));
            Assert.False(PurchaseOrderCostRules.AllLinesHaveValidUnitCost(new[] { 0m, 1.5m }, requirePositive: true));
        }
    }
}
