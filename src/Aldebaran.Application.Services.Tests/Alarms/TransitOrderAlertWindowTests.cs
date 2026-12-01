using Aldebaran.DataAccess.Core.Triggers.Orders;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Alarms
{
    /// <summary>Plazo de la alerta de OC en tránsito: solo OC con a lo sumo N días desde su creación (parámetro, 12 por defecto).</summary>
    public class TransitOrderAlertWindowTests
    {
        private static readonly DateTime Today = new(2026, 12, 1);

        [Theory]
        [InlineData("2026-12-01", 12, true)]   // creada hoy (día 0)
        [InlineData("2026-11-19", 12, true)]   // día 12: aún dentro
        [InlineData("2026-11-18", 12, false)]  // día 13: fuera
        [InlineData("2025-01-01", 0, true)]    // 0 = sin límite
        [InlineData("2025-01-01", -1, true)]
        public void WithinModificationWindow(string created, int maxDays, bool expected) =>
            Assert.Equal(expected, TransitOrderAlertRules.WithinModificationWindow(DateTime.Parse(created).AddHours(15), Today.AddHours(9), maxDays));

        [Fact]
        public void PurchaseOrderAgeDays_CuentaDiasCalendario() =>
            Assert.Equal(12, TransitOrderAlertRules.PurchaseOrderAgeDays(new DateTime(2026, 11, 19, 23, 0, 0), Today));

        [Fact]
        public void ParametroPorDefecto_12Dias() => Assert.Equal(12, new TransitOrderAlertSettings().MaxPurchaseOrderAgeDays);
    }
}
