using Aldebaran.Application.Services.Proformas;
using Aldebaran.DataAccess.Infraestructure.Repository.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>T20: decisión de la carga (nueva, ajuste o duplicada) según las versiones de la proforma.</summary>
    public class ProformaAdjustmentRulesTests
    {
        private static ProformaVersionRow V(int id, string status, short version, int? po = null, int? adjusts = null, int? statusOrder = null, string? statusName = null) =>
            new(id, status, version, po, adjusts, po == null && adjusts == null ? null : "0000001513", statusOrder, statusName, "f", "f", DateTime.Today, null, null);

        [Fact]
        public void SinVersiones_CargaNueva() => Assert.Equal(ProformaLoadDecision.New, ProformaAdjustmentRules.Decide(Array.Empty<ProformaVersionRow>()));

        [Fact]
        public void SoloDescartadas_CargaNueva() => Assert.Equal(ProformaLoadDecision.New, ProformaAdjustmentRules.Decide(new[] { V(1, "D", 1) }));

        [Fact]
        public void PendienteDeRevision_Duplicada()
        {
            var d = ProformaAdjustmentRules.Decide(new[] { V(1, "P", 1) });
            Assert.True(d.IsDuplicate);
            Assert.Contains("pendiente de revisión", d.Reason);
        }

        [Fact]
        public void OcPendiente_Ajuste_SiguienteVersion()
        {
            var d = ProformaAdjustmentRules.Decide(new[] { V(2, "A", 1, po: 1525, statusOrder: 1), V(7, "A", 2, po: 1525, adjusts: 1525, statusOrder: 1), V(8, "D", 3, adjusts: 1525) });
            Assert.False(d.IsDuplicate);
            Assert.Equal((1525, (short)4), (d.AdjustsPurchaseOrderId!.Value, d.VersionNumber)); // la v3 descartada conserva su número
        }

        [Theory]
        [InlineData(2, "Confirmada")]
        [InlineData(3, "Cancelada")]
        [InlineData(4, "Ajuste en aprobación")]
        public void OcNoPendiente_NoAdmiteAjuste(int statusOrder, string name)
        {
            var d = ProformaAdjustmentRules.Decide(new[] { V(2, "A", 1, po: 1525, statusOrder: statusOrder, statusName: name) });
            Assert.True(d.IsDuplicate);
            Assert.Contains("no admite ajuste", d.Reason);
        }

        [Fact]
        public void SinVariacionesNiLineasPorResolver_NoHayNadaQueAjustar()
        {
            Assert.True(ProformaAdjustmentRules.HasNothingToAdjust(Array.Empty<ProformaVariation>(), new[] { "I", "X" }));
        }

        [Fact]
        public void ConLineasPorResolver_SeCreaLaVersion()
        {
            Assert.False(ProformaAdjustmentRules.HasNothingToAdjust(Array.Empty<ProformaVariation>(), new[] { "I", "R" }));
            Assert.False(ProformaAdjustmentRules.HasNothingToAdjust(Array.Empty<ProformaVariation>(), new[] { "B" }));
        }

        [Fact]
        public void ConVariaciones_SeCreaLaVersion()
        {
            var variation = new ProformaVariation(ProformaVariationType.Quantity, 1, 1000, 1200, null, null);
            Assert.False(ProformaAdjustmentRules.HasNothingToAdjust(new[] { variation }, new[] { "I" }));
        }

        // ---------- OC existente con el número de proforma (p. ej. creada a mano) ----------
        private static (int, string, short, string) Po(int id, short statusOrder, string statusName) => (id, $"000000{id}", statusOrder, statusName);
        private static readonly ProformaVersionRow[] NoVersions = System.Array.Empty<ProformaVersionRow>();

        [Fact]
        public void OcExistente_SinOc_CargaNueva() =>
            Assert.Same(ProformaLoadDecision.New, ProformaAdjustmentRules.DecideExistingPurchaseOrder(new (int, string, short, string)[0], NoVersions));

        [Fact]
        public void OcExistente_SoloCancelada_CargaNueva() =>
            Assert.Same(ProformaLoadDecision.New, ProformaAdjustmentRules.DecideExistingPurchaseOrder(new[] { Po(10, 3, "Cancelada") }, NoVersions));

        [Fact]
        public void OcExistente_Pendiente_EsAjusteVersion1()
        {
            var d = ProformaAdjustmentRules.DecideExistingPurchaseOrder(new[] { Po(10, 3, "Cancelada"), Po(11, 1, "Pendiente") }, NoVersions);
            Assert.False(d.IsDuplicate);
            Assert.True(d.IsAdjustment);
            Assert.Equal(11, d.AdjustsPurchaseOrderId);
            Assert.Equal(1, d.VersionNumber);
        }

        [Fact]
        public void OcExistente_PendienteConCargasAnteriores_SigueLaNumeracion()
        {
            var d = ProformaAdjustmentRules.DecideExistingPurchaseOrder(new[] { Po(11, 1, "Pendiente") }, new[] { V(5, "X", 1), V(6, "A", 2, adjusts: 11) });
            Assert.Equal(11, d.AdjustsPurchaseOrderId);
            Assert.Equal(3, d.VersionNumber);
        }

        [Theory]
        [InlineData(2, "Confirmada")]
        [InlineData(4, "Ajuste en aprobación")]
        public void OcExistente_ConfirmadaOEnAprobacion_Rechaza(short statusOrder, string statusName)
        {
            var d = ProformaAdjustmentRules.DecideExistingPurchaseOrder(new[] { Po(11, statusOrder, statusName) }, NoVersions);
            Assert.True(d.IsDuplicate);
            Assert.Contains("00000011", d.Reason);
            Assert.Contains(statusName.ToLowerInvariant(), d.Reason);
        }

        [Fact]
        public void OcExistente_VariasNoCanceladas_Rechaza()
        {
            var d = ProformaAdjustmentRules.DecideExistingPurchaseOrder(new[] { Po(11, 1, "Pendiente"), Po(12, 1, "Pendiente") }, NoVersions);
            Assert.True(d.IsDuplicate);
            Assert.Contains("varias órdenes de compra", d.Reason);
        }
    }
}
