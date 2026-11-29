using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>T17: re-verificación antes de convertir la OC temporal en OC.</summary>
    public class ProformaApprovalRulesTests
    {
        private static ProformaReviewHeader Header(Action<ProformaReviewHeader>? change = null)
        {
            var h = new ProformaReviewHeader { ProviderId = 232, ProformaNumber = "FF1", RequestDate = new DateTime(2026, 11, 27), ExpectedReceiptDate = new DateTime(2026, 12, 20),
                                               ForwarderAgentId = 3, ShipmentForwarderAgentMethodId = 1 };
            change?.Invoke(h);
            return h;
        }

        private static ProformaApprovalLine Line(short n, int? reference, ProformaLineStatus status = ProformaLineStatus.Identified, int qty = 1000, decimal cost = 0.5m) =>
            new(n, reference, qty, cost, 2, status, status == ProformaLineStatus.Identified ? null : "Alerta.");

        [Fact]
        public void SinProblemas_SePuedeAprobar() =>
            Assert.Empty(ProformaApprovalRules.Verify(Header(), 500m, new[] { Line(1, 11), Line(2, 12, ProformaLineStatus.Excluded) }));

        [Fact]
        public void Encabezado_DatosQueExigeLaOc()
        {
            var problems = ProformaApprovalRules.Verify(new ProformaReviewHeader(), null, new[] { Line(1, 11) });
            Assert.Equal(6, problems.Count);
        }

        [Fact]
        public void LineasConAlerta_NoPermitenAprobar()
        {
            var problems = ProformaApprovalRules.Verify(Header(), null, new[] { Line(1, 11), Line(2, null, ProformaLineStatus.ToReview), Line(3, 13, ProformaLineStatus.Blocked) });
            Assert.Contains(problems, p => p.StartsWith("Línea L2 (Por revisar)"));
            Assert.Contains(problems, p => p.StartsWith("Línea L3 (Bloqueada)"));
        }

        [Fact]
        public void ReferenciasRepetidas_NoPermitenAprobar() =>
            Assert.Contains(ProformaApprovalRules.Verify(Header(), null, new[] { Line(1, 11), Line(4, 11) }), p => p.Contains("L1, L4"));

        [Fact]
        public void SinLineas_NoPermiteAprobar() =>
            Assert.Contains(ProformaApprovalRules.Verify(Header(), null, new[] { Line(1, 11, ProformaLineStatus.Excluded) }), p => p.Contains("al menos una línea"));

        [Fact]
        public void DiferenciaDeTotal_SoloSiSeAcepta()
        {
            var lines = new[] { Line(1, 11) }; // 500
            Assert.Contains(ProformaApprovalRules.Verify(Header(), 600m, lines), p => p.Contains("difiere"));
            Assert.Empty(ProformaApprovalRules.Verify(Header(h => h.DifferenceAccepted = true), 600m, lines));
            Assert.Empty(ProformaApprovalRules.Verify(Header(h => h.AdditionalCost = 100m), 600m, lines));
        }
    }
}
