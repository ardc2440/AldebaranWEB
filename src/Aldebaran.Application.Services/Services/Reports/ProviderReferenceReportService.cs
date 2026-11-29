using Aldebaran.Application.Services.Models.Reports;
using Aldebaran.DataAccess.Infraestructure.Repository.Reports;
using AutoMapper;
using Entities = Aldebaran.DataAccess.Entities.Reports;

namespace Aldebaran.Application.Services.Reports
{
    /// <summary>
    /// Orquestador de los casos de uso del reporte: obtiene las filas del repositorio
    /// y delega la forma del resultado en los builders (árbol o exportación).
    /// </summary>
    public class ProviderReferenceReportService : IProviderReferenceReportService
    {
        private readonly IProviderReferenceReportRepository _repository;
        private readonly IMapper _mapper;

        public ProviderReferenceReportService(IProviderReferenceReportRepository repository, IMapper mapper)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<ProviderReferenceReportResult> GetReportAsync(ProviderReferenceReportFilter filter, CancellationToken ct = default)
        {
            filter ??= new ProviderReferenceReportFilter();
            var rows = await GetRowsAsync(filter, ct);
            var otherPurchases = await GetOtherPurchasesAsync(filter, ct);
            return ProviderReferenceReportTreeBuilder.Build(rows, filter.IncludeInventory, otherPurchases);
        }

        public async Task<ProviderReferenceReportExport> GetExportAsync(ProviderReferenceReportFilter filter, CancellationToken ct = default)
        {
            filter ??= new ProviderReferenceReportFilter();
            var rows = await GetRowsAsync(filter, ct);
            var otherPurchases = await GetOtherPurchasesAsync(filter, ct);
            return ProviderReferenceReportExportRowBuilder.Build(rows, filter.IncludeInventory, otherPurchases);
        }

        /// <summary>Compras a otros proveedores solo con la opción activa; nulo en otro caso (el reporte queda como hoy).</summary>
        private async Task<IEnumerable<Entities.ProviderReferenceOtherPurchase>?> GetOtherPurchasesAsync(ProviderReferenceReportFilter filter, CancellationToken ct)
        {
            if (!filter.IncludeOtherPurchases)
                return null;

            if (filter.PurchaseFrom.HasValue && filter.PurchaseTo.HasValue && filter.PurchaseFrom.Value.Date > filter.PurchaseTo.Value.Date)
                throw new ArgumentException("La fecha inicial de las compras a otros proveedores no puede ser mayor que la fecha final.", nameof(filter));

            var dataFilter = _mapper.Map<Entities.ProviderReferenceReportFilter>(filter);
            return await _repository.GetOtherPurchasesAsync(dataFilter, ct);
        }

        private Task<IEnumerable<Entities.ProviderReferenceReport>> GetRowsAsync(ProviderReferenceReportFilter filter, CancellationToken ct)
        {
            var dataFilter = _mapper.Map<Entities.ProviderReferenceReportFilter>(filter);
            return _repository.GetProviderReferenceReportDataAsync(dataFilter, ct);
        }
    }
}
