using Aldebaran.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aldebaran.DataAccess.Infraestructure.Repository.Proformas
{
    public class TemporaryPurchaseOrderRepository : RepositoryBase<AldebaranDbContext>, ITemporaryPurchaseOrderRepository
    {
        public const string DiscardedStatus = "D";

        public TemporaryPurchaseOrderRepository(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        public async Task<bool> ExistsActiveAsync(int providerId, string proformaNumber, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.TemporaryPurchaseOrders.AsNoTracking()
                    .AnyAsync(o => o.ProviderId == providerId && o.ProformaNumber == proformaNumber && o.Status != DiscardedStatus, ct), ct);
        }

        public async Task<int> AddAsync(TemporaryPurchaseOrder order, CancellationToken ct = default)
        {
            return await ExecuteCommandAsync(async dbContext =>
            {
                dbContext.TemporaryPurchaseOrders.Add(order);
                await dbContext.SaveChangesAsync(ct);
                return order.TemporaryPurchaseOrderId;
            }, ct);
        }

        public async Task<TemporaryPurchaseOrder?> FindAsync(int temporaryPurchaseOrderId, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.TemporaryPurchaseOrders.AsNoTracking()
                    .Include(o => o.Provider)
                    .Include(o => o.Details).ThenInclude(d => d.ItemReference).ThenInclude(r => r!.Item)
                    .AsSplitQuery()
                    .FirstOrDefaultAsync(o => o.TemporaryPurchaseOrderId == temporaryPurchaseOrderId, ct), ct);
        }

        public async Task<IReadOnlyList<TemporaryPurchaseOrderRow>> SearchAsync(string? status, DateTime? from, DateTime? toExclusive, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
            {
                var query = dbContext.TemporaryPurchaseOrders.AsNoTracking().AsQueryable();
                if (status != null)
                    query = query.Where(o => o.Status == status);
                if (from != null)
                    query = query.Where(o => o.CreationDate >= from);
                if (toExclusive != null)
                    query = query.Where(o => o.CreationDate < toExclusive);

                var rows = await query
                    .OrderByDescending(o => o.CreationDate)
                    .Select(o => new
                    {
                        o.TemporaryPurchaseOrderId,
                        ProviderName = o.Provider != null ? o.Provider.ProviderName : null,
                        o.ProformaNumber,
                        o.ProformaDate,
                        o.FileName,
                        o.OriginalFileName,
                        o.CreationDate,
                        EmployeeName = dbContext.Employees.Where(e => e.EmployeeId == o.EmployeeId).Select(e => e.FullName).FirstOrDefault(),
                        o.Status,
                        o.ProformaTotal,
                        o.TotalValue,
                        PurchaseOrderNumber = dbContext.PurchaseOrders.Where(p => p.PurchaseOrderId == o.PurchaseOrderId).Select(p => p.OrderNumber).FirstOrDefault(),
                        Lines = o.Details.GroupBy(d => d.LineStatus).Select(g => new { g.Key, Count = g.Count() }).ToList()
                    })
                    .ToListAsync(ct);

                return (IReadOnlyList<TemporaryPurchaseOrderRow>)rows.Select(r => new TemporaryPurchaseOrderRow
                {
                    TemporaryPurchaseOrderId = r.TemporaryPurchaseOrderId,
                    ProviderName = r.ProviderName,
                    ProformaNumber = r.ProformaNumber,
                    ProformaDate = r.ProformaDate,
                    FileName = r.FileName,
                    OriginalFileName = r.OriginalFileName,
                    CreationDate = r.CreationDate,
                    EmployeeName = r.EmployeeName,
                    Status = r.Status,
                    ProformaTotal = r.ProformaTotal,
                    TotalValue = r.TotalValue,
                    PurchaseOrderNumber = r.PurchaseOrderNumber,
                    LineCounts = r.Lines.ToDictionary(l => l.Key, l => l.Count)
                }).ToList();
            }, ct);
        }
    }
}
