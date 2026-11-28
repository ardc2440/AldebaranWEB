using Aldebaran.DataAccess.Entities.Reports;

namespace Aldebaran.DataAccess.Infraestructure.Repository.Reports
{
    public interface IProviderReferenceReportRepository
    {
        Task<IEnumerable<ProviderReferenceReport>> GetProviderReferenceReportDataAsync(ProviderReferenceReportFilter filter, CancellationToken ct = default);

        /// <summary>OC no canceladas de las referencias del proveedor hechas a otros proveedores (rango opcional de fecha de solicitud).</summary>
        Task<IEnumerable<ProviderReferenceOtherPurchase>> GetOtherPurchasesAsync(ProviderReferenceReportFilter filter, CancellationToken ct = default);
    }
}
