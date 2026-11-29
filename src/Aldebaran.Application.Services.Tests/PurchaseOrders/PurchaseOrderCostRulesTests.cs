using Xunit;

namespace Aldebaran.Application.Services.Tests.PurchaseOrders
{
    public class PurchaseOrderCostRulesTests
    {
        [Fact]
        public void ValorLinea_EsCostoPorCantidadSolicitada()
        {
            Assert.Equal(251.25m, PurchaseOrderCostRules.CalculateLineValue(2.5125m, 100));
        }

        [Fact]
        public void Total_SumaLasLineas()
        {
            var total = PurchaseOrderCostRules.CalculateTotalValue(new[] { (1.2345m, 10), (0.5m, 3), (100m, 1) });

            Assert.Equal(113.845m, total);
        }

        [Fact]
        public void Total_SinLineas_EsCero()
        {
            Assert.Equal(0m, PurchaseOrderCostRules.CalculateTotalValue(Array.Empty<(decimal, int)>()));
        }

        [Fact]
        public void Total_OrdenAntiguaConCostosEnCero_EsCero()
        {
            Assert.Equal(0m, PurchaseOrderCostRules.CalculateTotalValue(new[] { (0m, 50), (0m, 20) }));
        }

        [Fact]
        public void Total_ConservaCuatroDecimales()
        {
            var total = PurchaseOrderCostRules.CalculateTotalValue(new[] { (0.0001m, 1), (0.0002m, 3) });

            Assert.Equal(0.0007m, total);
        }

        [Theory]
        [InlineData(null, false)]
        [InlineData("0", false)]
        [InlineData("-1", false)]
        [InlineData("0.0001", true)]
        [InlineData("15.5", true)]
        public void CostoUnitario_ObligatorioYMayorACero(string? value, bool expected)
        {
            decimal? unitCost = value is null ? null : decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal(expected, PurchaseOrderCostRules.IsValidUnitCost(unitCost));
        }

        [Theory]
        [InlineData("1.2345", true)]
        [InlineData("0.23765", true)]
        [InlineData("0.12345678", true)]
        [InlineData("0.123456789", false)]
        [InlineData("10", true)]
        public void CostoUnitario_MaximoOchoDecimales(string value, bool expected)
        {
            Assert.Equal(expected, PurchaseOrderCostRules.HasValidDecimals(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));
        }

        [Fact]
        public void Lineas_TodasConCosto_SonValidas()
        {
            Assert.True(PurchaseOrderCostRules.AllLinesHaveValidUnitCost(new[] { 1m, 0.0001m }));
        }

        [Fact]
        public void Lineas_UnaEnCero_NoSonValidas()
        {
            Assert.False(PurchaseOrderCostRules.AllLinesHaveValidUnitCost(new[] { 1m, 0m }));
        }
    }
}
