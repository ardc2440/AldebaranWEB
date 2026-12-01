using Aldebaran.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aldebaran.DataAccess.Core.Triggers.Orders
{
    /// <summary>
    /// Registra en el mismo SaveChanges la alerta de un pedido anulado: una alerta por pedido y tipo, con una línea por referencia
    /// que tenga OC en tránsito (Pendiente) que respaldaban el pedido (llegan en o antes de su fecha estimada de entrega) y la foto de esas OC.
    /// Si no hay ninguna no se registra nada.
    /// </summary>
    public class TransitOrderAlertBuilder
    {
        private readonly AldebaranDbContext _context;
        private readonly int _maxPurchaseOrderAgeDays;
        private readonly ILogger? _logger;

        public TransitOrderAlertBuilder(AldebaranDbContext context, TransitOrderAlertSettings? settings = null, ILogger? logger = null)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _maxPurchaseOrderAgeDays = (settings ?? new TransitOrderAlertSettings()).MaxPurchaseOrderAgeDays;
            _logger = logger;
        }

        public async Task AddReleaseAsync(int customerOrderId, string annulmentType, int referenceId, int releasedQuantity, CancellationToken ct)
        {
            if (releasedQuantity <= 0)
                return;

            var order = await _context.CustomerOrders.FindAsync(new object[] { customerOrderId }, ct);
            if (order == null)
                return;
            var deliveryDate = order.EstimatedDeliveryDate.Date;
            var purchaseOrders = await _context.PurchaseOrderDetails.AsNoTracking()
                .Where(d => d.ReferenceId == referenceId
                            && d.PurchaseOrder.ExpectedReceiptDate <= deliveryDate
                            && d.PurchaseOrder.StatusDocumentType.StatusOrder == TransitOrderAlertRules.PendingPurchaseOrderStatus
                            && d.PurchaseOrder.StatusDocumentType.DocumentType.DocumentTypeCode == "O")
                .Select(d => new { d.PurchaseOrderId, d.PurchaseOrder.OrderNumber, d.PurchaseOrder.CreationDate, d.PurchaseOrder.RequestDate, d.PurchaseOrder.ExpectedReceiptDate, d.RequestedQuantity })
                .ToListAsync(ct);
            if (purchaseOrders.Count == 0)
                return;

            // Solo las OC dentro del plazo en que el proveedor admite cancelarlas o modificarlas; las demás quedan en el log
            // (Consulta de Log) con el plazo parametrizado y su fecha de creación, para soportar por qué no hubo alerta.
            var today = DateTime.Today;
            var outOfWindow = purchaseOrders.Where(p => !TransitOrderAlertRules.WithinModificationWindow(p.CreationDate, today, _maxPurchaseOrderAgeDays)).ToList();
            if (outOfWindow.Count > 0)
            {
                var detailText = string.Join("; ", outOfWindow.Select(p =>
                    $"OC {p.OrderNumber} creada el {p.CreationDate:dd/MM/yyyy} ({TransitOrderAlertRules.PurchaseOrderAgeDays(p.CreationDate, today)} días)"));
                var anyLeft = outOfWindow.Count < purchaseOrders.Count;
                _logger?.LogInformation(
                    "Alerta de OC en tránsito {Result} para el pedido {CustomerOrderId} (anulación {AnnulmentType}, referencia {ReferenceId}, cantidad liberada {ReleasedQuantity}): " +
                    "plazo parametrizado {MaxAgeDays} días desde la creación de la OC; fuera de plazo: {PurchaseOrders}.",
                    anyLeft ? "sin las OC fuera de plazo" : "NO generada", customerOrderId, annulmentType, referenceId, releasedQuantity, _maxPurchaseOrderAgeDays, detailText);
                purchaseOrders = purchaseOrders.Except(outOfWindow).ToList();
                if (purchaseOrders.Count == 0)
                    return;
            }

            var alert = FindPendingAlert(customerOrderId, annulmentType);
            if (alert == null)
            {
                alert = new TransitOrderAlert
                {
                    CustomerOrderId = customerOrderId, AnnulmentType = annulmentType, AlertDate = DateTime.Now,
                    EmployeeId = await AnnulledByAsync(customerOrderId, annulmentType, ct)
                };
                _context.Add(alert);
            }

            var detail = alert.Details.FirstOrDefault(d => d.ReferenceId == referenceId);
            if (detail != null)
            {
                detail.ReleasedQuantity += releasedQuantity;
                detail.ResultingAvailable += releasedQuantity;
                return;
            }

            detail = new TransitOrderAlertDetail
            {
                ReferenceId = referenceId,
                ReleasedQuantity = releasedQuantity,
                ResultingAvailable = await ResultingAvailableAsync(referenceId, releasedQuantity, ct)
            };
            foreach (var po in purchaseOrders)
                detail.PurchaseOrders.Add(new TransitOrderAlertPurchaseOrder
                {
                    PurchaseOrderId = po.PurchaseOrderId, RequestDate = po.RequestDate, ExpectedReceiptDate = po.ExpectedReceiptDate, TransitQuantity = po.RequestedQuantity
                });
            alert.Details.Add(detail);
        }

        /// <summary>Alerta del mismo pedido y tipo que se está creando en este SaveChanges (varias líneas, un solo aviso).</summary>
        private TransitOrderAlert? FindPendingAlert(int customerOrderId, string annulmentType) =>
            _context.ChangeTracker.Entries<TransitOrderAlert>()
                .Where(e => e.State == EntityState.Added && e.Entity.CustomerOrderId == customerOrderId && e.Entity.AnnulmentType == annulmentType)
                .Select(e => e.Entity)
                .FirstOrDefault();

        /// <summary>
        /// Empleado que anuló el pedido: el del registro de cancelación, cierre o modificación que se guarda en este SaveChanges
        /// o, si el flujo lo guardó antes, el más reciente del pedido. Null si no hay registro.
        /// </summary>
        private async Task<int?> AnnulledByAsync(int customerOrderId, string annulmentType, CancellationToken ct)
        {
            switch (annulmentType)
            {
                case TransitOrderAlertRules.Cancellation:
                    return Added<CanceledCustomerOrder>(e => e.CustomerOrderId == customerOrderId)?.EmployeeId
                        ?? await _context.CanceledCustomerOrders.AsNoTracking().Where(e => e.CustomerOrderId == customerOrderId)
                            .OrderByDescending(e => e.CancellationDate).Select(e => (int?)e.EmployeeId).FirstOrDefaultAsync(ct);
                case TransitOrderAlertRules.Closure:
                    return Added<ClosedCustomerOrder>(e => e.CustomerOrderId == customerOrderId)?.EmployeeId
                        ?? await _context.ClosedCustomerOrders.AsNoTracking().Where(e => e.CustomerOrderId == customerOrderId)
                            .OrderByDescending(e => e.CloseDate).Select(e => (int?)e.EmployeeId).FirstOrDefaultAsync(ct);
                default:
                    return Added<ModifiedCustomerOrder>(e => e.CustomerOrderId == customerOrderId)?.EmployeeId
                        ?? await _context.ModifiedCustomerOrders.AsNoTracking().Where(e => e.CustomerOrderId == customerOrderId)
                            .OrderByDescending(e => e.ModificationDate).Select(e => (int?)e.EmployeeId).FirstOrDefaultAsync(ct);
            }
        }

        private TEntity? Added<TEntity>(Func<TEntity, bool> predicate) where TEntity : class =>
            _context.ChangeTracker.Entries<TEntity>().Where(e => e.State == EntityState.Added).Select(e => e.Entity).FirstOrDefault(predicate);

        /// <summary>Valores guardados (antes de este SaveChanges) para no depender del orden de los triggers de inventario.</summary>
        private async Task<int> ResultingAvailableAsync(int referenceId, int releasedQuantity, CancellationToken ct)
        {
            var committed = await _context.ItemReferences.AsNoTracking().Where(r => r.ReferenceId == referenceId)
                .Select(r => r.ReservedQuantity + r.OrderedQuantity).FirstOrDefaultAsync(ct);
            var physical = await _context.ReferencesWarehouses.AsNoTracking()
                .Where(w => w.ReferenceId == referenceId && (w.Warehouse.WarehouseCode == 1 || w.Warehouse.WarehouseCode == 2))
                .SumAsync(w => (int?)w.Quantity, ct) ?? 0;
            var transit = await _context.PurchaseOrderDetails.AsNoTracking()
                .Where(d => d.ReferenceId == referenceId
                            && (d.PurchaseOrder.StatusDocumentType.StatusOrder == 1 || d.PurchaseOrder.StatusDocumentType.StatusOrder == 4)
                            && d.PurchaseOrder.StatusDocumentType.DocumentType.DocumentTypeCode == "O")
                .SumAsync(d => (int?)d.RequestedQuantity, ct) ?? 0;
            return TransitOrderAlertRules.ResultingAvailable(physical, transit, committed, releasedQuantity);
        }
    }
}
