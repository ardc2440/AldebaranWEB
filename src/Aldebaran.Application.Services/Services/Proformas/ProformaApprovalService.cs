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

        public ProformaApprovalService(ITemporaryPurchaseOrderRepository repository, IProformaCatalogRepository catalogRepository, IPurchaseOrderService purchaseOrderService,
                                       IDocumentTypeService documentTypeService, IStatusDocumentTypeService statusDocumentTypeService)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _catalogRepository = catalogRepository ?? throw new ArgumentNullException(nameof(catalogRepository));
            _purchaseOrderService = purchaseOrderService ?? throw new ArgumentNullException(nameof(purchaseOrderService));
            _documentTypeService = documentTypeService ?? throw new ArgumentNullException(nameof(documentTypeService));
            _statusDocumentTypeService = statusDocumentTypeService ?? throw new ArgumentNullException(nameof(statusDocumentTypeService));
        }

        public async Task<IReadOnlyList<string>> VerifyAsync(int temporaryPurchaseOrderId, CancellationToken ct = default) =>
            (await VerifyOrderAsync(temporaryPurchaseOrderId, ct)).Problems;

        public async Task<int> ApproveAsync(int temporaryPurchaseOrderId, int employeeId, CancellationToken ct = default)
        {
            var (order, lines, problems) = await VerifyOrderAsync(temporaryPurchaseOrderId, ct);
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
