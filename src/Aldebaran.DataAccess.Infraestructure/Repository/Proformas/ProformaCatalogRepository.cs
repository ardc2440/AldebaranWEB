using Aldebaran.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aldebaran.DataAccess.Infraestructure.Repository.Proformas
{
    public class ProformaCatalogRepository : RepositoryBase<AldebaranDbContext>, IProformaCatalogRepository
    {
        public ProformaCatalogRepository(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        public async Task<IReadOnlyList<ProformaReferenceDictionary>> GetActiveDictionaryAsync(CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.ProformaReferenceDictionaries.AsNoTracking().Where(d => d.IsActive).ToListAsync(ct), ct);
        }

        public async Task<IReadOnlyList<Item>> GetItemsAsync(IReadOnlyCollection<string> internalReferences, CancellationToken ct = default)
        {
            if (internalReferences.Count == 0)
                return Array.Empty<Item>();
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.Items.AsNoTracking()
                    .Where(i => internalReferences.Contains(i.InternalReference))
                    .Include(i => i.ItemReferences).ThenInclude(r => r.ProviderReferences)
                    .AsSplitQuery()
                    .ToListAsync(ct), ct);
        }

        public async Task<IReadOnlyList<(int PurchaseOrderId, string OrderNumber, short StatusOrder, string StatusName)>> GetPurchaseOrdersByProformaAsync(int providerId, string proformaNumber, CancellationToken ct = default)
        {
            var number = (proformaNumber ?? string.Empty).Trim();
            if (number.Length == 0)
                return Array.Empty<(int, string, short, string)>();
            var orders = await ExecuteQueryAsync(async dbContext =>
                await (from o in dbContext.PurchaseOrders.AsNoTracking()
                       join s in dbContext.StatusDocumentTypes.AsNoTracking() on o.StatusDocumentTypeId equals s.StatusDocumentTypeId
                       where o.ProviderId == providerId && o.ProformaNumber != null && o.ProformaNumber.Trim() == number
                       orderby o.PurchaseOrderId
                       select new { o.PurchaseOrderId, o.OrderNumber, s.StatusOrder, s.StatusDocumentTypeName }).ToListAsync(ct), ct);
            return orders.Select(o => (o.PurchaseOrderId, o.OrderNumber, o.StatusOrder, o.StatusDocumentTypeName)).ToList();
        }

        public async Task<IReadOnlyList<(int ProviderId, string ProviderName)>> GetProvidersAsync(CancellationToken ct = default)
        {
            var providers = await ExecuteQueryAsync(async dbContext =>
                await dbContext.Providers.AsNoTracking().Select(p => new { p.ProviderId, p.ProviderName }).ToListAsync(ct), ct);
            return providers.Select(p => (p.ProviderId, p.ProviderName)).ToList();
        }

        public async Task<IReadOnlyList<ItemReference>> GetProviderReferencesAsync(int providerId, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.ItemReferences.AsNoTracking()
                    .Where(r => r.ProviderReferences.Any(p => p.ProviderId == providerId))
                    .Include(r => r.Item)
                    .OrderBy(r => r.Item.InternalReference).ThenBy(r => r.ReferenceName)
                    .ToListAsync(ct), ct);
        }

        public async Task<ItemReference?> FindReferenceAsync(int referenceId, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.ItemReferences.AsNoTracking()
                    .Include(r => r.Item).Include(r => r.ProviderReferences)
                    .FirstOrDefaultAsync(r => r.ReferenceId == referenceId, ct), ct);
        }

        public async Task<IReadOnlyList<ProformaReferenceDictionary>> GetDictionaryAsync(CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.ProformaReferenceDictionaries.AsNoTracking().OrderBy(d => d.SourceTerm).ThenBy(d => d.ReferenceName).ToListAsync(ct), ct);
        }

        public async Task<bool> ExistsActiveDictionaryEntryAsync(string sourceTerm, string referenceName, int? excludeId, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.ProformaReferenceDictionaries.AsNoTracking()
                    .AnyAsync(d => d.IsActive && d.SourceTerm == sourceTerm && d.ReferenceName == referenceName && d.ProformaReferenceDictionaryId != excludeId, ct), ct);
        }

        public async Task UpdateDictionaryEntryAsync(int id, string sourceTerm, string referenceName, bool isActive, CancellationToken ct = default)
        {
            await ExecuteCommandAsync(async dbContext =>
            {
                var entry = await dbContext.ProformaReferenceDictionaries.FirstOrDefaultAsync(d => d.ProformaReferenceDictionaryId == id, ct)
                            ?? throw new KeyNotFoundException("La equivalencia no existe.");
                entry.SourceTerm = sourceTerm;
                entry.ReferenceName = referenceName;
                entry.IsActive = isActive;
                await dbContext.SaveChangesAsync(ct);
            }, ct);
        }

        public async Task AddDictionaryEntryAsync(string sourceTerm, string referenceName, CancellationToken ct = default)
        {
            await ExecuteCommandAsync(async dbContext =>
            {
                if (await dbContext.ProformaReferenceDictionaries.AnyAsync(d => d.IsActive && d.SourceTerm == sourceTerm && d.ReferenceName == referenceName, ct))
                    return;
                dbContext.ProformaReferenceDictionaries.Add(new ProformaReferenceDictionary { SourceTerm = sourceTerm, ReferenceName = referenceName, IsActive = true, CreationDate = DateTime.Now });
                await dbContext.SaveChangesAsync(ct);
            }, ct);
        }
    }
}
