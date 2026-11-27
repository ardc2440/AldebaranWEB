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
    }
}
