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
        [InlineData(1000, 0, 1000)]
        [InlineData(1000, 400, 600)]
        [InlineData(1000, 1000, 0)]
        [InlineData(1000, 1200, 0)]
        public void CancelarOCerrar_LiberaLoNoEntregado(int requested, int delivered, int expected) =>
            Assert.Equal(expected, TransitOrderAlertRules.PendingQuantity(requested, delivered));

        [Theory]
        [InlineData(1000, 700, 300)]
        [InlineData(1000, 1000, 0)]
        [InlineData(1000, 1500, 0)]
        public void Modificar_SoloLaDisminucionLibera(int previous, int current, int expected) =>
            Assert.Equal(expected, TransitOrderAlertRules.DecreasedQuantity(previous, current));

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
