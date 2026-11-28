using Aldebaran.Application.Services.TransitOrderAlerts;
using Aldebaran.DataAccess.Entities;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Alarms
{
    public class TransitOrderAlertServiceTests
    {
        private static TransitOrderAlert Alert() => new()
        {
            TransitOrderAlertId = 5, CustomerOrderId = 9, AnnulmentType = "X", AlertDate = new DateTime(2026, 11, 28, 10, 0, 0),
            CustomerOrder = new CustomerOrder { OrderNumber = "0000012345", EstimatedDeliveryDate = new DateTime(2026, 12, 15), Customer = new Customer { CustomerName = "ANDRES PRUEBA" } },
            Details = new List<TransitOrderAlertDetail>
            {
                new()
                {
                    ReleasedQuantity = 300, ResultingAvailable = 1700,
                    ItemReference = new ItemReference { ReferenceName = "Negro", Item = new Item { InternalReference = "MU-496", ItemName = "BOTILITO" } },
                    PurchaseOrders = new List<TransitOrderAlertPurchaseOrder>
                    {
                        new() { PurchaseOrderId = 1525, TransitQuantity = 1000, RequestDate = new DateTime(2026, 11, 27), ExpectedReceiptDate = new DateTime(2026, 12, 10),
                                PurchaseOrder = new PurchaseOrder { OrderNumber = "0000001513", Provider = new Provider { ProviderName = "HANGZHOU PROSTAR" } } }
                    }
                }
            }
        };

        [Fact]
        public void Vista_ConTextosYReferencias()
        {
            var v = TransitOrderAlertService.ToView(Alert());
            Assert.Equal("Cierre con pendiente", v.AnnulmentTypeText);
            Assert.Equal("[MU-496] BOTILITO - Negro", v.ReferencesText);
            Assert.Equal(("0000001513", 1000), (v.References[0].PurchaseOrders[0].OrderNumber, v.References[0].PurchaseOrders[0].TransitQuantity));
        }

        [Theory]
        [InlineData("12345", true)]
        [InlineData("andres", true)]
        [InlineData("mu-496", true)]
        [InlineData("1513", true)]
        [InlineData("prostar", true)]
        [InlineData("cierre", true)]
        [InlineData("otro", false)]
        public void Busqueda(string search, bool expected) =>
            Assert.Equal(expected, TransitOrderAlertService.Matches(TransitOrderAlertService.ToView(Alert()), search));

        [Theory]
        [InlineData("C", "Cancelación")]
        [InlineData("X", "Cierre con pendiente")]
        [InlineData("D", "Disminución")]
        public void TiposDeAnulacion(string code, string text) => Assert.Equal(text, TransitOrderAlertTexts.AnnulmentType(code));

        [Fact]
        public void Correo_ConPedidoReferenciaYOc()
        {
            var body = TransitOrderAlertEmail.Body(new[] { TransitOrderAlertService.ToView(Alert()) });
            Assert.Contains("Pedido 0000012345 · ANDRES PRUEBA", body);
            Assert.Contains("Cierre con pendiente", body);
            Assert.Contains("[MU-496] BOTILITO - Negro", body);
            Assert.Contains("0000001513", body);
            Assert.Contains("1.700", body);
            Assert.Contains("10/12/2026", body);
        }

        [Fact]
        public void Correo_EscapaHtml()
        {
            var alert = Alert();
            alert.CustomerOrder.Customer.CustomerName = "<b>X</b>";
            Assert.Contains("&lt;b&gt;X&lt;/b&gt;", TransitOrderAlertEmail.Body(new[] { TransitOrderAlertService.ToView(alert) }));
        }
    }
}
