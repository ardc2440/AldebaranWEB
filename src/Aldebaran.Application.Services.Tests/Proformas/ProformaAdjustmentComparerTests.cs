using Aldebaran.Application.Services.Proformas;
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
    }
}
