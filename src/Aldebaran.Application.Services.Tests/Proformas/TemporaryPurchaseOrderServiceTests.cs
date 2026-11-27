using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Aldebaran.DataAccess.Entities;
using Aldebaran.DataAccess.Infraestructure.Repository.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>T15a: consulta de proformas cargadas.</summary>
    public class TemporaryPurchaseOrderServiceTests
    {
        private sealed class FakeRepository : ITemporaryPurchaseOrderRepository
        {
            public (string? Status, DateTime? From, DateTime? To) LastSearch;
            public IReadOnlyList<TemporaryPurchaseOrderRow> Rows = Array.Empty<TemporaryPurchaseOrderRow>();

            public Task<IReadOnlyList<TemporaryPurchaseOrderRow>> SearchAsync(string? status, DateTime? from, DateTime? toExclusive, CancellationToken ct = default)
            {
                LastSearch = (status, from, toExclusive);
                return Task.FromResult(Rows);
            }

            public Task<bool> ExistsActiveAsync(int providerId, string proformaNumber, CancellationToken ct = default, int? excludeId = null) => Task.FromResult(false);
            public Task UpdateHeaderAsync(TemporaryPurchaseOrder values, CancellationToken ct = default) => Task.CompletedTask;
            public Task SaveLineAsync(TemporaryPurchaseOrderDetail line, decimal totalValue, CancellationToken ct = default) => Task.CompletedTask;
            public Task<IReadOnlyList<(long Id, string EntityName, string EntityKey, string Action, DateTime ModifiedDate, string ModifierName)>> GetTrackAsync(int temporaryPurchaseOrderId, CancellationToken ct = default) =>
                Task.FromResult<IReadOnlyList<(long, string, string, string, DateTime, string)>>(Array.Empty<(long, string, string, string, DateTime, string)>());
            public bool FromProforma;
            public Task<bool> IsPurchaseOrderFromProformaAsync(int purchaseOrderId, CancellationToken ct = default) => Task.FromResult(FromProforma);
            public Task<IReadOnlyList<ProformaVersionRow>> GetProformaVersionsAsync(int providerId, string proformaNumber, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ProformaVersionRow>>(Array.Empty<ProformaVersionRow>());
            public Task<IReadOnlyList<ProformaVersionRow>> GetPurchaseOrderVersionsAsync(int purchaseOrderId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ProformaVersionRow>>(Array.Empty<ProformaVersionRow>());
            public Task<IReadOnlyList<TemporaryPurchaseOrderVariation>> GetVariationsAsync(int temporaryPurchaseOrderId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<TemporaryPurchaseOrderVariation>>(Array.Empty<TemporaryPurchaseOrderVariation>());
            public Task<IReadOnlyDictionary<int, (int TemporaryPurchaseOrderId, short VersionNumber)>> GetProformaModificationsAsync(IReadOnlyCollection<int> modifiedPurchaseOrderIds, CancellationToken ct = default) =>
                Task.FromResult<IReadOnlyDictionary<int, (int, short)>>(new Dictionary<int, (int, short)> { [10] = (7, 2) });
            public Task CloseAdjustmentAsync(int temporaryPurchaseOrderId, int purchaseOrderId, int modifiedPurchaseOrderId, int employeeId, IReadOnlyList<TemporaryPurchaseOrderVariation> variations, CancellationToken ct = default) => Task.CompletedTask;
            public Task CloseAsync(int temporaryPurchaseOrderId, string status, int? purchaseOrderId, int employeeId, string? reason, CancellationToken ct = default) => Task.CompletedTask;
            public Task<int> AddAsync(TemporaryPurchaseOrder order, CancellationToken ct = default) => Task.FromResult(0);
            public Task<TemporaryPurchaseOrder?> FindAsync(int temporaryPurchaseOrderId, CancellationToken ct = default) => Task.FromResult<TemporaryPurchaseOrder?>(null);
        }

        private readonly FakeRepository _repository = new();
        private TemporaryPurchaseOrderService Service => new(_repository);

        [Fact]
        public async Task Todas_NoFiltraPorEstado_YHastaIncluyeElDia()
        {
            await Service.SearchAsync(new TemporaryPurchaseOrderFilter { Status = "T", CreationFrom = new DateTime(2026, 11, 1, 15, 0, 0), CreationTo = new DateTime(2026, 11, 26) });
            Assert.Equal((null, new DateTime(2026, 11, 1), new DateTime(2026, 11, 27)), _repository.LastSearch);
        }

        [Fact]
        public async Task PorDefecto_SoloPendientes()
        {
            await Service.SearchAsync(new TemporaryPurchaseOrderFilter());
            Assert.Equal(("P", (DateTime?)null, (DateTime?)null), _repository.LastSearch);
        }

        [Fact]
        public async Task FechaInicialMayor_Error() =>
            await Assert.ThrowsAsync<ArgumentException>(() => Service.SearchAsync(new TemporaryPurchaseOrderFilter { CreationFrom = new DateTime(2026, 11, 2), CreationTo = new DateTime(2026, 11, 1) }));

        [Theory]
        [InlineData(false, false, true)]
        [InlineData(true, false, false)]
        [InlineData(true, true, true)]
        public async Task ModificarOc_DesdeProformaExigePerfilEspecial(bool fromProforma, bool hasRole, bool allowed)
        {
            _repository.FromProforma = fromProforma;
            Assert.Equal(allowed, await Service.CanModifyPurchaseOrderAsync(1525, hasRole));
        }

        [Fact]
        public async Task OrigenDeModificaciones_ManualOAjusteDesdeProforma()
        {
            var origins = await Service.GetModificationOriginsAsync(new[] { 10, 11 });
            Assert.Equal("Proforma", origins[10].Text);
            Assert.Equal(7, origins[10].TemporaryPurchaseOrderId);
            Assert.False(origins.ContainsKey(11)); // manual
        }

        [Fact]
        public async Task ConteoDeLineasPorEstado()
        {
            _repository.Rows = new[] { new TemporaryPurchaseOrderRow { TemporaryPurchaseOrderId = 5, Status = "P", FileName = "f", OriginalFileName = "o",
                LineCounts = new Dictionary<string, int> { ["I"] = 11, ["R"] = 5, ["B"] = 1, ["X"] = 2 } } };
            var row = Assert.Single(await Service.SearchAsync(new TemporaryPurchaseOrderFilter()));
            Assert.Equal((11, 5, 0, 1, 2, 6), (row.IdentifiedLines, row.ToReviewLines, row.NotFoundLines, row.BlockedLines, row.ExcludedLines, row.PendingLines));
            Assert.Equal("Pendiente", row.StatusText);
        }
    }
}
