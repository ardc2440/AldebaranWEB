using Aldebaran.Application.Services.Models;
using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.DataAccess.Entities;
using Aldebaran.DataAccess.Infraestructure.Repository.Proformas;
using ServiceModel = Aldebaran.Application.Services.Models;

namespace Aldebaran.Application.Services.Proformas
{
    public class ProformaApprovalService : IProformaApprovalService
    {
        public const int ReasonMaxLength = 250;
        private const string PurchaseOrderDocumentCode = "O";

        private readonly ITemporaryPurchaseOrderRepository _repository;
        private readonly IProformaCatalogRepository _catalogRepository;
        private readonly IPurchaseOrderService _purchaseOrderService;
        private readonly IDocumentTypeService _documentTypeService;
        private readonly IStatusDocumentTypeService _statusDocumentTypeService;
        private readonly IPurchaseOrderDetailService _purchaseOrderDetailService;

        public ProformaApprovalService(ITemporaryPurchaseOrderRepository repository, IProformaCatalogRepository catalogRepository, IPurchaseOrderService purchaseOrderService,
                                       IDocumentTypeService documentTypeService, IStatusDocumentTypeService statusDocumentTypeService, IPurchaseOrderDetailService purchaseOrderDetailService)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _catalogRepository = catalogRepository ?? throw new ArgumentNullException(nameof(catalogRepository));
            _purchaseOrderService = purchaseOrderService ?? throw new ArgumentNullException(nameof(purchaseOrderService));
            _documentTypeService = documentTypeService ?? throw new ArgumentNullException(nameof(documentTypeService));
            _statusDocumentTypeService = statusDocumentTypeService ?? throw new ArgumentNullException(nameof(statusDocumentTypeService));
            _purchaseOrderDetailService = purchaseOrderDetailService ?? throw new ArgumentNullException(nameof(purchaseOrderDetailService));
        }

        public async Task<IReadOnlyList<string>> VerifyAsync(int temporaryPurchaseOrderId, CancellationToken ct = default) =>
            (await VerifyOrderAsync(temporaryPurchaseOrderId, ct)).Problems;

        public async Task<int> ApproveAsync(int temporaryPurchaseOrderId, int employeeId, CancellationToken ct = default)
        {
            var (order, lines, problems) = await VerifyOrderAsync(temporaryPurchaseOrderId, ct);
            if (order.AdjustsPurchaseOrderId != null)
                throw new ArgumentException("Esta versión es un ajuste de una orden de compra: use Aplicar ajuste.");
            if (problems.Count > 0)
                throw new ArgumentException("No se puede aprobar: " + string.Join(" ", problems));
            if (await _repository.ExistsActiveAsync(order.ProviderId!.Value, order.ProformaNumber!, ct, order.TemporaryPurchaseOrderId))
                throw new ArgumentException($"La proforma {order.ProformaNumber} de este proveedor ya está en otra orden de compra temporal.");

            var documentType = await _documentTypeService.FindByCodeAsync(PurchaseOrderDocumentCode, ct) ?? throw new InvalidOperationException("No existe el tipo de documento de órdenes de compra.");
            var initialStatus = await _statusDocumentTypeService.FindByDocumentAndOrderAsync(documentType.DocumentTypeId, 1, ct) ?? throw new InvalidOperationException("No existe el estado inicial de las órdenes de compra.");
            var purchaseOrder = new ServiceModel.PurchaseOrder
            {
                ProviderId = order.ProviderId.Value,
                RequestDate = order.RequestDate!.Value,
                ExpectedReceiptDate = order.ExpectedReceiptDate!.Value,
                ForwarderAgentId = order.ForwarderAgentId,
                ShipmentForwarderAgentMethodId = order.ShipmentForwarderAgentMethodId,
                ProformaNumber = order.ProformaNumber!,
                ImportNumber = order.ImportNumber,
                EmbarkationPort = order.EmbarkationPort ?? string.Empty,
                AdditionalCost = order.AdditionalCost,
                EmployeeId = employeeId,
                CreationDate = DateTime.Now,
                StatusDocumentTypeId = initialStatus.StatusDocumentTypeId,
                PurchaseOrderDetails = lines.Where(l => l.Status == ProformaLineStatus.Identified).Select(l => new ServiceModel.PurchaseOrderDetail
                {
                    ReferenceId = l.ReferenceId!.Value,
                    WarehouseId = l.WarehouseId!.Value,
                    RequestedQuantity = l.Quantity!.Value,
                    UnitCost = l.UnitCost!.Value
                }).ToList()
            };
            var created = await _purchaseOrderService.AddAsync(purchaseOrder, ct);
            await _repository.CloseAsync(order.TemporaryPurchaseOrderId, TemporaryPurchaseOrderStatusText.Approved, created.PurchaseOrderId, employeeId, null, ct);
            return created.PurchaseOrderId;
        }

        public async Task<IReadOnlyList<ProformaVariationView>> GetVariationsAsync(int temporaryPurchaseOrderId, CancellationToken ct = default)
        {
            var order = await _repository.FindAsync(temporaryPurchaseOrderId, ct) ?? throw new ArgumentException("La orden de compra temporal no existe.");
            if (order.AdjustsPurchaseOrderId == null)
                return Array.Empty<ProformaVariationView>();
            if (order.Status != TemporaryPurchaseOrderStatusText.Pending)
                return await ToViewsAsync((await _repository.GetVariationsAsync(temporaryPurchaseOrderId, ct))
                    .Select(v => new ProformaVariation((ProformaVariationType)v.VariationType[0], v.ReferenceId, v.PreviousQuantity, v.NewQuantity, v.PreviousValue, v.NewValue)).ToList(), ct);
            var comparison = await CompareAsync(order, ct);
            // OC manual: conservar o retirar las referencias que no trae la proforma. Se puede volver a conservar una referencia
            // retirada desde aquí cuando la retiró el usuario (línea excluida agregada por él).
            var userRemoved = order.Details.Where(d => d.LineStatus == "X" && d.IsAddedByUser && d.ReferenceId != null).Select(d => d.ReferenceId!.Value).ToHashSet();
            return await ToViewsAsync(comparison.Variations, ct, v => (
                comparison.IsManual && v.Type == ProformaVariationType.Kept,
                comparison.IsManual && v.Type == ProformaVariationType.Removed && v.ReferenceId != null && userRemoved.Contains(v.ReferenceId.Value)));
        }

        public async Task<ProformaAdjustmentPlan> PrepareAdjustmentAsync(int temporaryPurchaseOrderId, CancellationToken ct = default)
        {
            var (order, lines, problems) = await VerifyOrderAsync(temporaryPurchaseOrderId, ct);
            if (order.AdjustsPurchaseOrderId == null)
                throw new ArgumentException("Esta orden de compra temporal no es un ajuste.");
            if (problems.Count > 0)
                throw new ArgumentException("No se puede aplicar el ajuste: " + string.Join(" ", problems));
            var (purchaseOrder, currentDetails, allVariations, _) = await CompareAsync(order, ct, lines);
            var variations = ProformaAdjustmentComparer.Changes(allVariations);
            if (purchaseOrder.StatusDocumentType?.StatusOrder != ProformaAdjustmentRules.PendingStatusOrder)
                throw new ArgumentException($"La orden de compra {purchaseOrder.OrderNumber} ya no está en tránsito (estado {purchaseOrder.StatusDocumentType?.StatusDocumentTypeName}): no admite ajuste.");
            if (variations.Count == 0)
                throw new ArgumentException("La proforma no cambia la orden de compra: no hay nada que ajustar. Descarte esta versión.");

            purchaseOrder.AdditionalCost = order.AdditionalCost;
            purchaseOrder.ExpectedReceiptDate = order.ExpectedReceiptDate ?? purchaseOrder.ExpectedReceiptDate;
            purchaseOrder.PurchaseOrderDetails = lines.Where(l => l.Status == ProformaLineStatus.Identified).Select(l => new ServiceModel.PurchaseOrderDetail
            {
                PurchaseOrderDetailId = currentDetails.FirstOrDefault(d => d.ReferenceId == l.ReferenceId)?.PurchaseOrderDetailId ?? 0,
                PurchaseOrderId = purchaseOrder.PurchaseOrderId,
                ReferenceId = l.ReferenceId!.Value,
                WarehouseId = l.WarehouseId!.Value,
                RequestedQuantity = l.Quantity!.Value,
                UnitCost = l.UnitCost!.Value
            }).ToList();
            // OC manual: las referencias que no trae la proforma y se conservan siguen en la OC tal como están.
            var kept = allVariations.Where(v => v.Type == ProformaVariationType.Kept && v.ReferenceId != null).Select(v => v.ReferenceId!.Value).ToHashSet();
            foreach (var detail in currentDetails.Where(d => kept.Contains(d.ReferenceId)))
                purchaseOrder.PurchaseOrderDetails.Add(new ServiceModel.PurchaseOrderDetail
                {
                    PurchaseOrderDetailId = detail.PurchaseOrderDetailId, PurchaseOrderId = purchaseOrder.PurchaseOrderId, ReferenceId = detail.ReferenceId,
                    WarehouseId = detail.WarehouseId, RequestedQuantity = detail.RequestedQuantity, UnitCost = detail.UnitCost
                });
            return new ProformaAdjustmentPlan { PurchaseOrder = purchaseOrder, Variations = allVariations };
        }

        public async Task<int> ApplyAdjustmentAsync(int temporaryPurchaseOrderId, ProformaAdjustmentPlan plan, ServiceModel.Reason reason,
                                                    IEnumerable<ServiceModel.CustomerOrderAffectedByPurchaseOrderUpdate> ordersAffected, int employeeId, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(plan);
            ArgumentNullException.ThrowIfNull(reason);
            var current = await PrepareAdjustmentAsync(temporaryPurchaseOrderId, ct); // re-verifica justo antes de aplicar
            // Se guardan solo las variaciones que cambian la OC (las referencias conservadas de una OC manual son informativas).
            var variations = ProformaAdjustmentComparer.Changes(current.Variations).Select(v => new TemporaryPurchaseOrderVariation
            {
                VariationType = ((char)v.Type).ToString(), ReferenceId = v.ReferenceId, PreviousQuantity = v.PreviousQuantity, NewQuantity = v.NewQuantity,
                PreviousValue = v.PreviousValue, NewValue = v.NewValue
            }).ToList();
            // Modificación de la OC y cierre de la versión en una sola transacción.
            return await _purchaseOrderService.UpdateFromProformaAsync(current.PurchaseOrder.PurchaseOrderId, current.PurchaseOrder, reason, ordersAffected,
                temporaryPurchaseOrderId, employeeId, variations, ct);
        }

        public async Task<IReadOnlyList<ProformaVersionView>> GetVersionsAsync(int purchaseOrderId, CancellationToken ct = default)
        {
            var result = new List<ProformaVersionView>();
            foreach (var v in await _repository.GetPurchaseOrderVersionsAsync(purchaseOrderId, ct))
            {
                var variations = v.AdjustsPurchaseOrderId == null ? Array.Empty<ProformaVariationView>() : await GetVariationsAsync(v.TemporaryPurchaseOrderId, ct);
                result.Add(new ProformaVersionView(v.TemporaryPurchaseOrderId, v.VersionNumber, v.AdjustsPurchaseOrderId != null, v.Status, v.OriginalFileName, v.FileName,
                    v.CreationDate, v.ClosingDate, v.ClosingReason, variations));
            }
            return result;
        }

        /// <summary>OC actual y sus líneas frente a las líneas identificadas de la versión de ajuste.</summary>
        private async Task<(ServiceModel.PurchaseOrder PurchaseOrder, IReadOnlyList<ServiceModel.PurchaseOrderDetail> Details, IReadOnlyList<ProformaVariation> Variations, bool IsManual)> CompareAsync(
            TemporaryPurchaseOrder order, CancellationToken ct, IReadOnlyList<ProformaApprovalLine>? lines = null)
        {
            var purchaseOrder = await _purchaseOrderService.FindAsync(order.AdjustsPurchaseOrderId!.Value, ct)
                                ?? throw new ArgumentException("La orden de compra que ajusta esta proforma ya no existe.");
            var details = (await _purchaseOrderDetailService.GetByPurchaseOrderIdAsync(purchaseOrder.PurchaseOrderId, ct)).ToList();
            var proformaLines = lines != null
                ? lines.Where(l => l.Status == ProformaLineStatus.Identified).Select(l => new ProformaComparableLine(l.ReferenceId!.Value, l.Quantity!.Value, l.UnitCost!.Value))
                : order.Details.Where(d => d.LineStatus == "I" && d.ReferenceId != null && d.RequestedQuantity != null && d.UnitCost != null)
                               .Select(d => new ProformaComparableLine(d.ReferenceId!.Value, d.RequestedQuantity!.Value, d.UnitCost!.Value));
            var manual = ProformaAdjustmentRules.IsManualPurchaseOrder(await _repository.GetPurchaseOrderVersionsAsync(purchaseOrder.PurchaseOrderId, ct), purchaseOrder.PurchaseOrderId);
            var removed = ProformaAdjustmentRules.RemovedReferenceIds(order.Details.Select(d => (d.ReferenceId, d.LineStatus)));
            var variations = ProformaAdjustmentComparer.Compare(
                details.Select(d => new ProformaComparableLine(d.ReferenceId, d.RequestedQuantity, d.UnitCost)).ToList(),
                proformaLines.GroupBy(l => l.ReferenceId).Select(g => g.First()).ToList(),
                purchaseOrder.AdditionalCost, order.AdditionalCost, manual, removed);
            return (purchaseOrder, details, variations, manual);
        }

        private async Task<IReadOnlyList<ProformaVariationView>> ToViewsAsync(IReadOnlyList<ProformaVariation> variations, CancellationToken ct,
            Func<ProformaVariation, (bool CanRemove, bool CanKeep)>? actions = null)
        {
            var texts = new Dictionary<int, string>();
            foreach (var id in variations.Where(v => v.ReferenceId != null).Select(v => v.ReferenceId!.Value).Distinct())
            {
                var reference = await _catalogRepository.FindReferenceAsync(id, ct);
                texts[id] = reference == null ? $"Referencia {id}" : $"[{reference.Item.InternalReference}] {reference.Item.ItemName} - {reference.ReferenceName}";
            }
            return variations.Select(v =>
            {
                var (canRemove, canKeep) = actions?.Invoke(v) ?? (false, false);
                return new ProformaVariationView(v.Type, v.Label, v.ReferenceId == null ? null : texts[v.ReferenceId.Value],
                    v.PreviousQuantity, v.NewQuantity, v.PreviousValue, v.NewValue, v.ReferenceId, canRemove, canKeep);
            }).ToList();
        }

        public async Task DiscardAsync(int temporaryPurchaseOrderId, int employeeId, string reason, CancellationToken ct = default)
        {
            reason = reason?.Trim() ?? string.Empty;
            if (reason.Length == 0 || reason.Length > ReasonMaxLength)
                throw new ArgumentException($"El motivo es requerido (máximo {ReasonMaxLength} caracteres).");
            var order = await FindPendingAsync(temporaryPurchaseOrderId, ct);
            await _repository.CloseAsync(order.TemporaryPurchaseOrderId, TemporaryPurchaseOrderStatusText.Discarded, null, employeeId, reason, ct);
        }

        /// <summary>Re-evalúa cada línea con los datos actuales del maestro y guarda el estado si cambió.</summary>
        private async Task<(TemporaryPurchaseOrder Order, IReadOnlyList<ProformaApprovalLine> Lines, IReadOnlyList<string> Problems)> VerifyOrderAsync(int id, CancellationToken ct)
        {
            var order = await FindPendingAsync(id, ct);
            var lines = new List<ProformaApprovalLine>();
            foreach (var detail in order.Details.OrderBy(d => d.LineNumber))
            {
                var current = (ProformaLineStatus)detail.LineStatus[0];
                var (status, note) = current == ProformaLineStatus.Excluded
                    ? (current, detail.StatusNote)
                    : await EvaluateAsync(detail, order.ProviderId, ct);
                if (status != current || note != detail.StatusNote)
                {
                    detail.LineStatus = ((char)status).ToString();
                    detail.StatusNote = note;
                    detail.ItemReference = null;
                    await _repository.SaveLineAsync(detail, order.TotalValue, ct);
                }
                lines.Add(new ProformaApprovalLine(detail.LineNumber, detail.ReferenceId, detail.RequestedQuantity, detail.UnitCost, detail.WarehouseId, status, note));
            }
            var header = new ProformaReviewHeader
            {
                ProviderId = order.ProviderId, ProformaNumber = order.ProformaNumber, ProformaDate = order.ProformaDate, RequestDate = order.RequestDate,
                ExpectedReceiptDate = order.ExpectedReceiptDate, ForwarderAgentId = order.ForwarderAgentId, ShipmentForwarderAgentMethodId = order.ShipmentForwarderAgentMethodId,
                ImportNumber = order.ImportNumber, EmbarkationPort = order.EmbarkationPort, AdditionalCost = order.AdditionalCost, DifferenceAccepted = order.DifferenceAccepted
            };
            return (order, lines, ProformaApprovalRules.Verify(header, order.ProformaTotal, lines));
        }

        private async Task<(ProformaLineStatus, string?)> EvaluateAsync(TemporaryPurchaseOrderDetail detail, int? providerId, CancellationToken ct)
        {
            var reference = detail.ReferenceId == null ? null : await _catalogRepository.FindReferenceAsync(detail.ReferenceId.Value, ct);
            if (detail.ReferenceId != null && reference == null)
                return (ProformaLineStatus.NotFound, "La referencia ya no existe en Aldebaran.");
            var catalogReference = reference == null ? null
                : new ProformaCatalogReference(reference.ReferenceId, reference.ReferenceName, reference.IsActive, providerId == null || reference.ProviderReferences.Any(p => p.ProviderId == providerId));
            var (status, note) = ProformaLineReviewRules.Evaluate(new ProformaLineReviewInput(catalogReference, reference?.Item.IsActive ?? true, detail.RequestedQuantity, detail.UnitCost, false));
            // Línea sin referencia que el usuario no ha tocado: se conserva la alerta de la carga (dice qué texto no se identificó).
            if (detail.ReferenceId == null && !detail.IsUserModified && !string.IsNullOrEmpty(detail.StatusNote) && status != ProformaLineStatus.Blocked)
                note = detail.StatusNote;
            if (detail.WarehouseId == null)
            {
                status = status == ProformaLineStatus.Identified ? ProformaLineStatus.ToReview : status;
                note = string.Join(" ", new[] { note, "Seleccione la bodega." }.Where(n => n != null));
            }
            return (status, note);
        }

        private async Task<TemporaryPurchaseOrder> FindPendingAsync(int id, CancellationToken ct)
        {
            var order = await _repository.FindAsync(id, ct) ?? throw new ArgumentException("La orden de compra temporal no existe.");
            if (order.Status != TemporaryPurchaseOrderStatusText.Pending)
                throw new ArgumentException("La orden de compra temporal ya fue aprobada o descartada.");
            return order;
        }
    }
}
