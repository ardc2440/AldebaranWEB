using Aldebaran.Application.Services.Proformas;
using Aldebaran.DataAccess.Infraestructure.Repository.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>T21: comparación OC en tránsito ↔ proforma modificada.</summary>
    public class ProformaAdjustmentComparerTests
    {
        private static readonly ProformaComparableLine[] Oc = { new(11, 1000, 0.30m), new(12, 500, 0.40m), new(13, 200, 1.00m) };

        [Fact]
        public void SinCambios_SinVariaciones() =>
            Assert.Empty(ProformaAdjustmentComparer.Compare(Oc, Oc, 0, 0));

        [Fact]
        public void DetectaCadaTipoDeVariacion()
        {
            var proforma = new ProformaComparableLine[] { new(11, 1200, 0.30m), new(12, 500, 0.38m), new(14, 300, 2.00m) };
            var v = ProformaAdjustmentComparer.Compare(Oc, proforma, 0, 150m);
            Assert.Contains(v, x => x.Type == ProformaVariationType.Quantity && x.ReferenceId == 11 && x.PreviousQuantity == 1000 && x.NewQuantity == 1200);
            Assert.Contains(v, x => x.Type == ProformaVariationType.UnitCost && x.ReferenceId == 12 && x.PreviousValue == 0.40m && x.NewValue == 0.38m);
            Assert.Contains(v, x => x.Type == ProformaVariationType.Added && x.ReferenceId == 14 && x.NewQuantity == 300);
            Assert.Contains(v, x => x.Type == ProformaVariationType.Removed && x.ReferenceId == 13 && x.PreviousQuantity == 200);
            Assert.Contains(v, x => x.Type == ProformaVariationType.AdditionalCost && x.PreviousValue == 0 && x.NewValue == 150m);
            Assert.Equal(5, v.Count);
        }

        [Fact]
        public void CantidadYCostoEnLaMismaReferencia_DosVariaciones()
        {
            var v = ProformaAdjustmentComparer.Compare(new ProformaComparableLine[] { new(11, 1000, 0.30m) }, new ProformaComparableLine[] { new(11, 900, 0.31m) }, 0, 0);
            Assert.Equal(new[] { ProformaVariationType.Quantity, ProformaVariationType.UnitCost }, v.Select(x => x.Type));
        }

        [Fact]
        public void Etiquetas() =>
            Assert.Equal("Referencia retirada", new ProformaVariation(ProformaVariationType.Removed, 1, 1, null, null, null).Label);

        // ---------- OC creada a mano: las referencias que no trae la proforma se conservan salvo que el usuario las retire ----------
        private static readonly ProformaComparableLine[] Manual = { new(1, 1000, 0m), new(2, 500, 0m), new(3, 200, 0m) };
        private static readonly ProformaComparableLine[] OnlyFirst = { new(1, 1000, 1.25m) };

        [Fact]
        public void OcManual_ReferenciasQueNoVienen_SeConservan()
        {
            var v = ProformaAdjustmentComparer.Compare(Manual, OnlyFirst, 0, 0, keepMissing: true);
            Assert.Equal(2, v.Count(x => x.Type == ProformaVariationType.Kept));
            Assert.DoesNotContain(v, x => x.Type == ProformaVariationType.Removed);
            var change = Assert.Single(ProformaAdjustmentComparer.Changes(v));
            Assert.Equal(ProformaVariationType.UnitCost, change.Type);
        }

        [Fact]
        public void OcManual_ReferenciaRetiradaPorElUsuario_SeRetira()
        {
            var v = ProformaAdjustmentComparer.Compare(Manual, OnlyFirst, 0, 0, keepMissing: true, removedReferenceIds: new[] { 3 });
            Assert.Equal(2, v.Single(x => x.Type == ProformaVariationType.Kept).ReferenceId);
            Assert.Equal(3, v.Single(x => x.Type == ProformaVariationType.Removed).ReferenceId);
        }

        [Fact]
        public void OcDesdeProforma_ReferenciasQueNoVienen_SeRetiran()
        {
            var v = ProformaAdjustmentComparer.Compare(Manual, OnlyFirst, 0, 0);
            Assert.Equal(2, v.Count(x => x.Type == ProformaVariationType.Removed));
            Assert.DoesNotContain(v, x => x.Type == ProformaVariationType.Kept);
        }

        [Fact]
        public void SoloConservadas_NoHayNadaQueAjustar()
        {
            var v = ProformaAdjustmentComparer.Compare(new ProformaComparableLine[] { new(1, 1000, 1.25m), new(2, 5, 0m) }, OnlyFirst, 0, 0, keepMissing: true);
            Assert.True(ProformaAdjustmentRules.HasNothingToAdjust(v, new[] { "I" }));
        }

        [Fact]
        public void ReferenciasRetiradas_SoloLasQueNoTienenLineaIdentificada()
        {
            var removed = ProformaAdjustmentRules.RemovedReferenceIds(new (int?, string)[] { (1, "I"), (1, "X"), (2, "X"), (null, "X"), (3, "R") });
            Assert.Equal(new[] { 2 }, removed);
        }

        [Fact]
        public void OcManual_SinCargaInicialQueLaCreara()
        {
            ProformaVersionRow V(int po, int? adjusts, string status) => new(1, status, 1, po, adjusts, "x", 1, "Pendiente", "f", "f", DateTime.Today, null, null);
            Assert.True(ProformaAdjustmentRules.IsManualPurchaseOrder(new[] { V(0, 9, "A") }, 9));
            Assert.False(ProformaAdjustmentRules.IsManualPurchaseOrder(new[] { V(9, null, "A") }, 9));
        }
    }
}
