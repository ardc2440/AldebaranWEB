using Aldebaran.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aldebaran.DataAccess.Infraestructure.Repository.Proformas
{
    public class TemporaryPurchaseOrderRepository : RepositoryBase<AldebaranDbContext>, ITemporaryPurchaseOrderRepository
    {
        public const string DiscardedStatus = "D";
        /// <summary>Proforma única: un solo cargue pendiente por proveedor + número (índice UQ_TEMPORARY_PURCHASE_ORDERS_PROFORMA).</summary>
        public const string PendingStatus = "P";

        public TemporaryPurchaseOrderRepository(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        public async Task<bool> ExistsActiveAsync(int providerId, string proformaNumber, CancellationToken ct = default, int? excludeId = null)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.TemporaryPurchaseOrders.AsNoTracking()
                    .AnyAsync(o => o.ProviderId == providerId && o.ProformaNumber == proformaNumber && o.Status == PendingStatus && o.TemporaryPurchaseOrderId != excludeId, ct), ct);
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
                    .Include(o => o.PurchaseOrder)
                    .Include(o => o.AdjustsPurchaseOrder)
                    .Include(o => o.Details).ThenInclude(d => d.ItemReference).ThenInclude(r => r!.Item)
                    .AsSplitQuery()
                    .FirstOrDefaultAsync(o => o.TemporaryPurchaseOrderId == temporaryPurchaseOrderId, ct), ct);
        }

        public async Task UpdateHeaderAsync(TemporaryPurchaseOrder values, CancellationToken ct = default)
        {
            await ExecuteCommandAsync(async dbContext =>
            {
                var order = await dbContext.TemporaryPurchaseOrders.FirstOrDefaultAsync(o => o.TemporaryPurchaseOrderId == values.TemporaryPurchaseOrderId, ct)
                            ?? throw new KeyNotFoundException($"La orden de compra temporal {values.TemporaryPurchaseOrderId} no existe.");
                order.ProviderId = values.ProviderId;
                order.ProformaNumber = values.ProformaNumber;
                order.ProformaDate = values.ProformaDate;
                order.RequestDate = values.RequestDate;
                order.ExpectedReceiptDate = values.ExpectedReceiptDate;
                order.ForwarderAgentId = values.ForwarderAgentId;
                order.ShipmentForwarderAgentMethodId = values.ShipmentForwarderAgentMethodId;
                order.ImportNumber = values.ImportNumber;
                order.EmbarkationPort = values.EmbarkationPort;
                order.AdditionalCost = values.AdditionalCost;
                order.TotalValue = values.TotalValue;
                order.DifferenceAccepted = values.DifferenceAccepted;
                await dbContext.SaveChangesAsync(ct);
            }, ct);
        }

        public async Task SaveLineAsync(TemporaryPurchaseOrderDetail line, decimal totalValue, CancellationToken ct = default)
        {
            await ExecuteCommandAsync(async dbContext =>
            {
                var order = await dbContext.TemporaryPurchaseOrders.FirstOrDefaultAsync(o => o.TemporaryPurchaseOrderId == line.TemporaryPurchaseOrderId, ct)
                            ?? throw new KeyNotFoundException($"La orden de compra temporal {line.TemporaryPurchaseOrderId} no existe.");
                if (line.TemporaryPurchaseOrderDetailId == 0)
                {
                    line.LineNumber = (short)((await dbContext.TemporaryPurchaseOrderDetails.Where(d => d.TemporaryPurchaseOrderId == order.TemporaryPurchaseOrderId)
                                                     .MaxAsync(d => (short?)d.LineNumber, ct) ?? 0) + 1);
                    dbContext.TemporaryPurchaseOrderDetails.Add(line);
                }
                else
                {
                    var current = await dbContext.TemporaryPurchaseOrderDetails.FirstOrDefaultAsync(d => d.TemporaryPurchaseOrderDetailId == line.TemporaryPurchaseOrderDetailId && d.TemporaryPurchaseOrderId == order.TemporaryPurchaseOrderId, ct)
                                  ?? throw new KeyNotFoundException("La línea no existe.");
                    current.ReferenceId = line.ReferenceId;
                    current.WarehouseId = line.WarehouseId;
                    current.RequestedQuantity = line.RequestedQuantity;
                    current.UnitCost = line.UnitCost;
                    current.LineStatus = line.LineStatus;
                    current.StatusNote = line.StatusNote;
                    current.IsUserModified = line.IsUserModified;
                }
                order.TotalValue = totalValue;
                await dbContext.SaveChangesAsync(ct);
            }, ct);
        }

        public async Task CloseAsync(int temporaryPurchaseOrderId, string status, int? purchaseOrderId, int employeeId, string? reason, CancellationToken ct = default)
        {
            await ExecuteCommandAsync(async dbContext =>
            {
                var order = await dbContext.TemporaryPurchaseOrders.FirstOrDefaultAsync(o => o.TemporaryPurchaseOrderId == temporaryPurchaseOrderId, ct)
                            ?? throw new KeyNotFoundException($"La orden de compra temporal {temporaryPurchaseOrderId} no existe.");
                order.Status = status;
                order.PurchaseOrderId = purchaseOrderId;
                order.ClosedByEmployeeId = employeeId;
                order.ClosingDate = DateTime.Now;
                order.ClosingReason = reason;
                await dbContext.SaveChangesAsync(ct);
            }, ct);
        }

        public async Task<IReadOnlyList<(long Id, string EntityName, string EntityKey, string Action, DateTime ModifiedDate, string ModifierName)>> GetTrackAsync(int temporaryPurchaseOrderId, CancellationToken ct = default)
        {
            // ENTITY_KEY es text (no admite "="): se busca por ENTITY_KEY_HASH, como la consulta del Track (índice IX_track_Entity_Key).
            var orderKey = $"{{\"TemporaryPurchaseOrderId\":\"{temporaryPurchaseOrderId}\"}}";
            return await ExecuteQueryAsync(async dbContext =>
            {
                var rows = await dbContext.Tracks.FromSqlInterpolated($@"
                        SELECT t.ID, t.ENTITY_NAME, t.ENTITY_KEY, t.ACTION, t.DATA_LOG, t.MODIFIED_DATE, t.MODIFIER_NAME
                          FROM log.track t
                         WHERE (t.ENTITY_NAME = 'TemporaryPurchaseOrder' AND t.ENTITY_KEY_HASH = HASHBYTES('SHA2_256', CAST({orderKey} AS varchar(max))))
                            OR (t.ENTITY_NAME = 'TemporaryPurchaseOrderDetail' AND t.ENTITY_KEY_HASH IN (
                                SELECT HASHBYTES('SHA2_256', CAST('{{""TemporaryPurchaseOrderDetailId"":""' + CAST(d.TEMPORARY_PURCHASE_ORDER_DETAIL_ID AS varchar(12)) + '""}}' AS varchar(max)))
                                  FROM dbo.TEMPORARY_PURCHASE_ORDER_DETAILS d WHERE d.TEMPORARY_PURCHASE_ORDER_ID = {temporaryPurchaseOrderId}))")
                    .AsNoTracking()
                    .Select(t => new { t.Id, t.EntityName, t.EntityKey, t.Action, t.ModifiedDate, t.ModifierName })
                    .ToListAsync(ct);
                return (IReadOnlyList<(long, string, string, string, DateTime, string)>)rows
                    .OrderByDescending(r => r.ModifiedDate).ThenByDescending(r => r.Id)
                    .Select(r => ((long)r.Id, r.EntityName, r.EntityKey ?? string.Empty, r.Action, r.ModifiedDate, r.ModifierName)).ToList();
            }, ct);
        }

        public async Task<IReadOnlyList<ProformaVersionRow>> GetProformaVersionsAsync(int providerId, string proformaNumber, CancellationToken ct = default) =>
            await GetVersionsAsync(o => o.ProviderId == providerId && o.ProformaNumber == proformaNumber, ct);

        public async Task<IReadOnlyList<ProformaVersionRow>> GetPurchaseOrderVersionsAsync(int purchaseOrderId, CancellationToken ct = default) =>
            await GetVersionsAsync(o => (o.PurchaseOrderId == purchaseOrderId && o.AdjustsPurchaseOrderId == null) || o.AdjustsPurchaseOrderId == purchaseOrderId, ct);

        private async Task<IReadOnlyList<ProformaVersionRow>> GetVersionsAsync(System.Linq.Expressions.Expression<Func<TemporaryPurchaseOrder, bool>> filter, CancellationToken ct)
        {
            return await ExecuteQueryAsync(async dbContext =>
            {
                var rows = await dbContext.TemporaryPurchaseOrders.AsNoTracking().Where(filter)
                    .Select(o => new
                    {
                        o.TemporaryPurchaseOrderId, o.Status, o.VersionNumber, o.PurchaseOrderId, o.AdjustsPurchaseOrderId,
                        TargetId = o.AdjustsPurchaseOrderId ?? o.PurchaseOrderId,
                        o.OriginalFileName, o.FileName, o.CreationDate, o.ClosingDate, o.ClosingReason
                    })
                    .OrderBy(o => o.VersionNumber).ThenBy(o => o.CreationDate)
                    .ToListAsync(ct);
                var targetIds = rows.Where(r => r.TargetId != null).Select(r => r.TargetId!.Value).Distinct().ToList();
                var orders = await dbContext.PurchaseOrders.AsNoTracking().Where(p => targetIds.Contains(p.PurchaseOrderId))
                    .Select(p => new { p.PurchaseOrderId, p.OrderNumber, StatusOrder = (int?)p.StatusDocumentType.StatusOrder, StatusName = p.StatusDocumentType.StatusDocumentTypeName })
                    .ToDictionaryAsync(p => p.PurchaseOrderId, ct);
                return (IReadOnlyList<ProformaVersionRow>)rows.Select(r =>
                {
                    var po = r.TargetId != null && orders.TryGetValue(r.TargetId.Value, out var p) ? p : null;
                    return new ProformaVersionRow(r.TemporaryPurchaseOrderId, r.Status, r.VersionNumber, r.PurchaseOrderId, r.AdjustsPurchaseOrderId,
                        po?.OrderNumber, po?.StatusOrder, po?.StatusName, r.OriginalFileName, r.FileName, r.CreationDate, r.ClosingDate, r.ClosingReason);
                }).ToList();
            }, ct);
        }

        public async Task<IReadOnlyList<TemporaryPurchaseOrderVariation>> GetVariationsAsync(int temporaryPurchaseOrderId, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.TemporaryPurchaseOrderVariations.AsNoTracking().Where(v => v.TemporaryPurchaseOrderId == temporaryPurchaseOrderId)
                    .OrderBy(v => v.TemporaryPurchaseOrderVariationId).ToListAsync(ct), ct);
        }

        public async Task CloseAdjustmentAsync(int temporaryPurchaseOrderId, int purchaseOrderId, int modifiedPurchaseOrderId, int employeeId, IReadOnlyList<TemporaryPurchaseOrderVariation> variations, CancellationToken ct = default)
        {
            await ExecuteCommandAsync(async dbContext =>
            {
                await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
                var order = await dbContext.TemporaryPurchaseOrders.FirstOrDefaultAsync(o => o.TemporaryPurchaseOrderId == temporaryPurchaseOrderId, ct)
                            ?? throw new KeyNotFoundException($"La orden de compra temporal {temporaryPurchaseOrderId} no existe.");
                foreach (var variation in variations)
                {
                    variation.TemporaryPurchaseOrderId = temporaryPurchaseOrderId;
                    dbContext.TemporaryPurchaseOrderVariations.Add(variation);
                }
                order.Status = "A";
                order.PurchaseOrderId = purchaseOrderId;
                order.ModifiedPurchaseOrderId = modifiedPurchaseOrderId;
                order.ClosedByEmployeeId = employeeId;
                order.ClosingDate = DateTime.Now;
                await dbContext.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }, ct);
        }

        public async Task<IReadOnlyDictionary<int, (int TemporaryPurchaseOrderId, short VersionNumber)>> GetProformaModificationsAsync(IReadOnlyCollection<int> modifiedPurchaseOrderIds, CancellationToken ct = default)
        {
            if (modifiedPurchaseOrderIds.Count == 0)
                return new Dictionary<int, (int, short)>();
            return await ExecuteQueryAsync(async dbContext =>
            {
                var rows = await dbContext.TemporaryPurchaseOrders.AsNoTracking()
                    .Where(o => o.ModifiedPurchaseOrderId != null && modifiedPurchaseOrderIds.Contains(o.ModifiedPurchaseOrderId.Value))
                    .Select(o => new { Id = o.ModifiedPurchaseOrderId!.Value, o.TemporaryPurchaseOrderId, o.VersionNumber })
                    .ToListAsync(ct);
                return (IReadOnlyDictionary<int, (int, short)>)rows.ToDictionary(r => r.Id, r => (r.TemporaryPurchaseOrderId, r.VersionNumber));
            }, ct);
        }

        public async Task<bool> IsPurchaseOrderFromProformaAsync(int purchaseOrderId, CancellationToken ct = default)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.TemporaryPurchaseOrders.AsNoTracking().AnyAsync(o => o.PurchaseOrderId == purchaseOrderId && o.Status == "A", ct), ct);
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
                        o.VersionNumber,
                        AdjustsNumber = dbContext.PurchaseOrders.Where(p => p.PurchaseOrderId == o.AdjustsPurchaseOrderId).Select(p => p.OrderNumber).FirstOrDefault(),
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
                    VersionNumber = r.VersionNumber,
                    AdjustsPurchaseOrderNumber = r.AdjustsNumber,
                    LineCounts = r.Lines.ToDictionary(l => l.Key, l => l.Count)
                }).ToList();
            }, ct);
        }
    }
}
