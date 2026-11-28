using Aldebaran.DataAccess.Core.Triggers.Orders;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Alarms
{
    /// <summary>RQM Alerta de OC en tránsito por pedidos anulados: reglas de cantidad liberada y disponible resultante.</summary>
    public class TransitOrderAlertRulesTests
    {
        [Theory]
        [InlineData(6, "C")]
        [InlineData(5, "X")]
        [InlineData(1, null)]
        [InlineData(2, null)]
        [InlineData(4, null)]
        public void TipoDeAnulacionSegunEstadoDelPedido(short statusOrder, string? expected) =>
            Assert.Equal(expected, TransitOrderAlertRules.AnnulmentTypeForStatus(statusOrder));

        [Theory]
        [InlineData(1000, 0, 0, 1000)]
        [InlineData(1000, 300, 0, 700)]
        [InlineData(1000, 300, 400, 300)]
        [InlineData(1000, 0, 1000, 0)]
        [InlineData(1000, 600, 600, 0)]
        public void CancelarOCerrar_LiberaElPendientePorAtender(int requested, int processed, int delivered, int expected) =>
            Assert.Equal(expected, TransitOrderAlertRules.PendingQuantity(requested, processed, delivered));

        [Theory]
        [InlineData(1000, 700, 0, 0, 300)]
        [InlineData(1000, 1000, 0, 0, 0)]
        [InlineData(1000, 1500, 0, 0, 0)]
        [InlineData(1000, 200, 500, 200, 300)] // disminuye 800 pero solo había 300 pendientes por atender
        public void Modificar_LiberaLaDisminucionSinPasarDelPendiente(int previous, int current, int processed, int delivered, int expected) =>
            Assert.Equal(expected, TransitOrderAlertRules.DecreasedQuantity(previous, current, processed, delivered));

        [Theory]
        [InlineData("2026-12-01", "2026-12-15", true)]
        [InlineData("2026-12-15", "2026-12-15", true)]
        [InlineData("2027-01-10", "2026-12-15", false)]
        public void SoloLasOcQueLleganAntesDeLaEntregaRespaldanElPedido(string receipt, string delivery, bool expected) =>
            Assert.Equal(expected, TransitOrderAlertRules.SupportsOrder(DateTime.Parse(receipt), DateTime.Parse(delivery)));

        [Fact]
        public void DisponibleResultante_SumaLoLiberado()
        {
            // físico 500 + tránsito 2.000 − comprometido (1.800 − 1.000 liberados) = 1.700
            Assert.Equal(1700, TransitOrderAlertRules.ResultingAvailable(500, 2000, 1800, 1000));
        }

        [Fact]
        public void TransitoEsSoloPendiente() => Assert.Equal(1, TransitOrderAlertRules.PendingPurchaseOrderStatus);
    }
}
