using Aldebaran.Application.Services.Reports;
using Xunit;
using Entities = Aldebaran.DataAccess.Entities.Reports;
using Rpt = Aldebaran.Application.Services.Models.Reports;

namespace Aldebaran.Application.Services.Tests.Reports
{
    /// <summary>RQM Compras a otros proveedores (Opción B, incluye A): árbol y exportación.</summary>
    public class ProviderReferenceOtherPurchasesTests
    {
        private static Entities.ProviderReferenceReport Row(int provider, int reference, string referenceName, short? warehouse = null, int? amount = null) => new()
        {
            ProviderId = provider, ProviderCode = $"P{provider}", ProviderName = $"Proveedor {provider}",
            LineId = 1, LineCode = "L1", LineName = "Importados",
            ItemId = 10, InternalReference = "IR-10", ItemName = "Agenda",
            ReferenceId = reference, ReferenceCode = $"R{reference}", ReferenceName = referenceName, ProviderReferenceName = $"PR{reference}",
            ConfirmedAmount = 10, ReservedAmount = 2, AvailableAmount = 8,
            WarehouseId = warehouse, WarehouseName = warehouse == null ? null : $"B{warehouse}", Amount = amount
        };

        private static Entities.ProviderReferenceOtherPurchase Purchase(int provider, int reference, int orderId, string otherName, DateTime date,
            int requested, int? received, string status) => new()
        {
            ProviderId = provider, ReferenceId = reference, PurchaseOrderId = orderId, OrderNumber = orderId.ToString("0000000000"),
            RequestDate = date, OtherProviderId = 900 + otherName.Length, OtherProviderCode = $"C-{otherName}", OtherProviderName = otherName,
            RequestedQuantity = requested, ReceivedQuantity = received, StatusName = status
        };

        private static List<Entities.ProviderReferenceReport> Rows() => new()
        {
            Row(1, 100, "Roja", 1, 5), Row(1, 100, "Roja", 2, 3),
            Row(1, 101, "Negra", 1, 1), Row(1, 101, "Negra", 2, 4),
            Row(2, 100, "Roja", 1, 5), Row(2, 100, "Roja", 2, 3)
        };

        private static List<Entities.ProviderReferenceOtherPurchase> Purchases() => new()
        {
            Purchase(1, 100, 7, "Zeta", new DateTime(2026, 1, 10), 500, 480, "Confirmada"),
            Purchase(1, 100, 9, "Beta", new DateTime(2026, 3, 1), 300, null, "Pendiente"),
            Purchase(1, 100, 8, "Zeta", new DateTime(2026, 2, 5), 200, null, "Ajuste en aprobación"),
            // Compra del proveedor 2 sobre la misma referencia: no debe mezclarse con el proveedor 1
            Purchase(2, 100, 5, "Alfa", new DateTime(2025, 6, 1), 100, 100, "Confirmada")
        };

        private static Rpt.ProviderReferenceReportReference Reference(Rpt.ProviderReferenceReportResult result, int provider, int reference) =>
            result.Providers.Single(p => p.ProviderId == provider).Lines.SelectMany(l => l.Items).SelectMany(i => i.References).Single(r => r.ReferenceId == reference);

        [Fact]
        public void Arbol_SinOpcion_IgualAlActual()
        {
            var result = ProviderReferenceReportTreeBuilder.Build(Rows(), true);

            Assert.False(result.IncludeOtherPurchases);
            Assert.All(result.Providers.SelectMany(p => p.Lines).SelectMany(l => l.Items).SelectMany(i => i.References), r => Assert.False(r.HasOtherPurchases));
        }

        [Fact]
        public void Arbol_ConOpcion_CuelgaLasOcDeCadaProveedorReferencia()
        {
            var result = ProviderReferenceReportTreeBuilder.Build(Rows(), true, Purchases());

            Assert.True(result.IncludeOtherPurchases);
            var roja1 = Reference(result, 1, 100);
            Assert.Equal(3, roja1.Purchases.Count);
            Assert.Equal(2, roja1.Warehouses.Count);
            Assert.Single(Reference(result, 2, 100).Purchases);
            Assert.False(Reference(result, 1, 101).HasOtherPurchases);
        }

        [Fact]
        public void Arbol_OpcionA_OtrosProveedoresSinRepetirYOrdenados()
        {
            var roja1 = Reference(ProviderReferenceReportTreeBuilder.Build(Rows(), true, Purchases()), 1, 100);
            Assert.Equal(new[] { "Beta", "Zeta" }, roja1.OtherProviders);
        }

        [Fact]
        public void Arbol_DetalleOrdenadoPorProveedorYFechaDescendente()
        {
            var roja1 = Reference(ProviderReferenceReportTreeBuilder.Build(Rows(), false, Purchases()), 1, 100);
            Assert.Equal(new[] { 9, 8, 7 }, roja1.Purchases.Select(p => p.PurchaseOrderId));
            Assert.Null(roja1.Purchases.Single(p => p.PurchaseOrderId == 9).ReceivedQuantity);
            Assert.Equal(480, roja1.Purchases.Single(p => p.PurchaseOrderId == 7).ReceivedQuantity);
        }

        [Fact]
        public void Arbol_ConOpcionSinCompras_ConservaReferencias()
        {
            var result = ProviderReferenceReportTreeBuilder.Build(Rows(), true, Enumerable.Empty<Entities.ProviderReferenceOtherPurchase>());
            Assert.True(result.IncludeOtherPurchases);
            Assert.False(Reference(result, 1, 100).HasOtherPurchases);
            Assert.Equal(2, result.Providers.Count);
        }

        [Fact]
        public void Exportacion_SinOpcion_IgualAlActual()
        {
            var export = ProviderReferenceReportExportRowBuilder.Build(Rows(), true);
            Assert.False(export.IncludeOtherPurchases);
            Assert.Equal(3, export.Count);
            Assert.Empty(export.InventoryOtherPurchaseRows);
        }

        [Fact]
        public void Exportacion_ConOpcionEInventario_UnaFilaPorOcYReferenciasSinCompras()
        {
            var export = ProviderReferenceReportExportRowBuilder.Build(Rows(), true, Purchases());

            Assert.True(export.IncludeOtherPurchases);
            Assert.Empty(export.InventoryReferences);
            // Proveedor 1: Roja con 3 OC + Negra sin compras (1 fila vacía); Proveedor 2: Roja con 1 OC
            Assert.Equal(5, export.Count);
            var negra = export.InventoryOtherPurchaseRows.Single(r => r.ReferenceName == "Negra");
            Assert.Equal(string.Empty, negra.OrderNumber);
            Assert.Null(negra.RequestedQuantity);
            Assert.Equal(4, negra.FreeZone);
            var pendiente = export.InventoryOtherPurchaseRows.Single(r => r.OrderNumber == "0000000009");
            Assert.Equal("Beta", pendiente.OtherProviderName);
            Assert.Null(pendiente.ReceivedQuantity);
            Assert.Equal(5, pendiente.LocalWarehouse);
        }

        [Fact]
        public void Exportacion_ConOpcionSinInventario_ColumnasDeOcSinCantidadesDeInventario()
        {
            var rows = Rows().DistinctBy(r => (r.ProviderId, r.ReferenceId)).Select(r => { r.WarehouseId = null; r.Amount = null; return r; });
            var export = ProviderReferenceReportExportRowBuilder.Build(rows, false, Purchases());

            Assert.Equal(5, export.Count);
            Assert.Equal(500, export.OtherPurchaseRows.Single(r => r.OrderNumber == "0000000007").RequestedQuantity);
            var columns = typeof(Rpt.ProviderReferenceReportOtherPurchaseExportRow).GetProperties().Select(p => p.Name).ToList();
            Assert.DoesNotContain("LocalWarehouse", columns);
            Assert.Contains("ReceivedQuantity", columns);
        }

        [Fact]
        public void Exportacion_ColumnasActualesSeConservanAlInicio()
        {
            var actual = typeof(Rpt.ProviderReferenceReportInventoryExportRow).GetProperties().Select(p => p.Name).ToList();
            var nuevas = typeof(Rpt.ProviderReferenceReportInventoryOtherPurchaseExportRow).GetProperties().Select(p => p.Name).ToList();
            Assert.Equal(actual, nuevas.Take(actual.Count));
        }
    }
}
