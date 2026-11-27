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

        public async Task<bool> ExistsActiveAsync(int providerId, string proformaNumber, CancellationToken ct = default, int? excludeId = null)
        {
            return await ExecuteQueryAsync(async dbContext =>
                await dbContext.TemporaryPurchaseOrders.AsNoTracking()
                    .AnyAsync(o => o.ProviderId == providerId && o.ProformaNumber == proformaNumber && o.Status != DiscardedStatus && o.TemporaryPurchaseOrderId != excludeId, ct), ct);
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
            return await ExecuteQueryAsync(async dbContext =>
            {
                var orderKey = System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, string> { ["TemporaryPurchaseOrderId"] = temporaryPurchaseOrderId.ToString() });
                var detailKeys = (await dbContext.TemporaryPurchaseOrderDetails.AsNoTracking()
                        .Where(d => d.TemporaryPurchaseOrderId == temporaryPurchaseOrderId).Select(d => d.TemporaryPurchaseOrderDetailId).ToListAsync(ct))
                    .Select(id => System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, string> { ["TemporaryPurchaseOrderDetailId"] = id.ToString() }))
                    .ToList();
                var rows = await dbContext.Tracks.AsNoTracking()
                    .Where(t => (t.EntityName == nameof(TemporaryPurchaseOrder) && t.EntityKey == orderKey)
                             || (t.EntityName == nameof(TemporaryPurchaseOrderDetail) && detailKeys.Contains(t.EntityKey)))
                    .OrderByDescending(t => t.ModifiedDate).ThenByDescending(t => t.Id)
                    .Select(t => new { t.Id, t.EntityName, t.EntityKey, t.Action, t.ModifiedDate, t.ModifierName })
                    .ToListAsync(ct);
                return (IReadOnlyList<(long, string, string, string, DateTime, string)>)rows.Select(r => ((long)r.Id, r.EntityName, r.EntityKey ?? string.Empty, r.Action, r.ModifiedDate, r.ModifierName)).ToList();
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
