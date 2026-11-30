using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.DataAccess.Entities;
using Aldebaran.DataAccess.Infraestructure.Repository.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    public class ProformaReviewService : IProformaReviewService
    {
        private const int TermMaxLength = 50;
        private readonly ITemporaryPurchaseOrderRepository _repository;
        private readonly IProformaCatalogRepository _catalogRepository;
        private readonly IProformaFileStorage _storage;
        private readonly IProformaDocumentReader _reader;

        private readonly IPurchaseOrderDetailService _purchaseOrderDetailService;
        private readonly IProformaDocumentPreviewer _previewer;

        public ProformaReviewService(ITemporaryPurchaseOrderRepository repository, IProformaCatalogRepository catalogRepository,
                                     IProformaFileStorage storage, IProformaDocumentReader reader, IPurchaseOrderDetailService purchaseOrderDetailService,
                                     IProformaDocumentPreviewer previewer)
        {
            _previewer = previewer ?? throw new ArgumentNullException(nameof(previewer));
            _purchaseOrderDetailService = purchaseOrderDetailService ?? throw new ArgumentNullException(nameof(purchaseOrderDetailService));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _catalogRepository = catalogRepository ?? throw new ArgumentNullException(nameof(catalogRepository));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        }

        public async Task<ProformaReview?> GetAsync(int temporaryPurchaseOrderId, CancellationToken ct = default)
        {
            var order = await _repository.FindAsync(temporaryPurchaseOrderId, ct);
            if (order == null)
                return null;
            var rows = order.ReadContent != null ? ProformaTemporaryOrderMapper.DeserializeRows(order.ReadContent) : ReadRows(order.FileName, order.OriginalFileName);
            var providers = await _catalogRepository.GetProvidersAsync(ct);
            var review = new ProformaReview
            {
                TemporaryPurchaseOrderId = order.TemporaryPurchaseOrderId,
                Status = order.Status,
                FileName = order.FileName,
                OriginalFileName = order.OriginalFileName,
                ReadProviderId = order.ReadProviderId,
                ReadProviderName = providers.FirstOrDefault(p => p.ProviderId == order.ReadProviderId).ProviderName,
                ReadProformaNumber = order.ReadProformaNumber,
                ReadProformaDate = order.ReadProformaDate,
                ProformaTotal = order.ProformaTotal,
                TotalValue = order.TotalValue,
                PurchaseOrderId = order.PurchaseOrderId,
                PurchaseOrderNumber = order.PurchaseOrder?.OrderNumber,
                ClosingReason = order.ClosingReason,
                AdjustsPurchaseOrderId = order.AdjustsPurchaseOrderId,
                AdjustsPurchaseOrderNumber = order.AdjustsPurchaseOrder?.OrderNumber,
                VersionNumber = order.VersionNumber,
                Rows = rows,
                Header = new ProformaReviewHeader
                {
                    ProviderId = order.ProviderId,
                    ProformaNumber = order.ProformaNumber,
                    ProformaDate = order.ProformaDate,
                    RequestDate = order.RequestDate,
                    ExpectedReceiptDate = order.ExpectedReceiptDate,
                    ForwarderAgentId = order.ForwarderAgentId,
                    ShipmentForwarderAgentMethodId = order.ShipmentForwarderAgentMethodId,
                    ImportNumber = order.ImportNumber,
                    EmbarkationPort = order.EmbarkationPort,
                    AdditionalCost = order.AdditionalCost,
                    DifferenceAccepted = order.DifferenceAccepted
                }
            };
            review.Lines.AddRange(order.Details.OrderBy(d => d.LineNumber).Select(d => ToLine(d, rows)));
            return review;
        }

        public async Task<IReadOnlyList<ProformaReferenceOption>> GetReferencesAsync(int providerId, CancellationToken ct = default) =>
            (await _catalogRepository.GetProviderReferencesAsync(providerId, ct))
                .Select(r => new ProformaReferenceOption(r.ReferenceId, r.Item.InternalReference, r.Item.ItemName, r.ReferenceName, r.IsActive && r.Item.IsActive))
                .ToList();

        public async Task UpdateHeaderAsync(int temporaryPurchaseOrderId, ProformaReviewHeader header, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(header);
            var order = await FindEditableAsync(temporaryPurchaseOrderId, ct);
            var error = ProformaReviewRules.ValidateHeader(header);
            if (error != null)
                throw new ArgumentException(error);
            header.ProformaNumber = header.ProformaNumber?.Trim();
            if (header.ProviderId != null && !string.IsNullOrEmpty(header.ProformaNumber)
                && await _repository.ExistsActiveAsync(header.ProviderId.Value, header.ProformaNumber, ct, temporaryPurchaseOrderId))
                throw new ArgumentException($"La proforma {header.ProformaNumber} de este proveedor ya está en otra orden de compra temporal.");

            await _repository.UpdateHeaderAsync(new TemporaryPurchaseOrder
            {
                TemporaryPurchaseOrderId = temporaryPurchaseOrderId,
                ProviderId = header.ProviderId,
                ProformaNumber = header.ProformaNumber,
                ProformaDate = header.ProformaDate,
                RequestDate = header.RequestDate,
                ExpectedReceiptDate = header.ExpectedReceiptDate,
                ForwarderAgentId = header.ForwarderAgentId,
                ShipmentForwarderAgentMethodId = header.ShipmentForwarderAgentMethodId,
                ImportNumber = header.ImportNumber?.Trim(),
                EmbarkationPort = header.EmbarkationPort?.Trim(),
                AdditionalCost = header.AdditionalCost,
                DifferenceAccepted = header.DifferenceAccepted,
                TotalValue = ProformaReviewRules.TotalValue(order.Details.Select(d => (d.LineStatus, d.RequestedQuantity, d.UnitCost)), header.AdditionalCost)
            }, ct);
        }

        public async Task<ProformaReviewLine> UpdateLineAsync(int temporaryPurchaseOrderId, int detailId, ProformaLineEdit edit, CancellationToken ct = default)
        {
            var order = await FindEditableAsync(temporaryPurchaseOrderId, ct);
            var detail = order.Details.FirstOrDefault(d => d.TemporaryPurchaseOrderDetailId == detailId) ?? throw new ArgumentException("La línea no existe.");
            var changed = detail.ReferenceId != edit.ReferenceId || detail.RequestedQuantity != edit.Quantity || detail.UnitCost != edit.UnitCost
                          || detail.WarehouseId != edit.WarehouseId || (detail.LineStatus == "X") != edit.Excluded;
            await ApplyAsync(detail, edit, order.ProviderId, ct);
            detail.IsUserModified |= changed;
            return await SaveAsync(order, detail, ct);
        }

        public async Task<ProformaReviewLine> AddLineAsync(int temporaryPurchaseOrderId, ProformaLineEdit edit, CancellationToken ct = default)
        {
            var order = await FindEditableAsync(temporaryPurchaseOrderId, ct);
            var detail = new TemporaryPurchaseOrderDetail { TemporaryPurchaseOrderId = temporaryPurchaseOrderId, IsAddedByUser = true, IsUserModified = true };
            await ApplyAsync(detail, edit, order.ProviderId, ct);
            order.Details.Add(detail);
            return await SaveAsync(order, detail, ct);
        }

        public async Task RemovePurchaseOrderReferenceAsync(int temporaryPurchaseOrderId, int referenceId, CancellationToken ct = default)
        {
            var order = await FindEditableAsync(temporaryPurchaseOrderId, ct);
            if (order.AdjustsPurchaseOrderId == null)
                throw new ArgumentException("Esta orden de compra temporal no es un ajuste de una orden de compra.");
            if (order.Details.Any(d => d.ReferenceId == referenceId && d.LineStatus != "X"))
                throw new ArgumentException("La referencia viene en la proforma: para retirarla edite su línea y márquela como excluida.");
            if (order.Details.Any(d => d.ReferenceId == referenceId && d.LineStatus == "X"))
                return; // ya está retirada
            var current = (await _purchaseOrderDetailService.GetByPurchaseOrderIdAsync(order.AdjustsPurchaseOrderId.Value, ct)).FirstOrDefault(d => d.ReferenceId == referenceId)
                          ?? throw new ArgumentException("La referencia no está en la orden de compra.");
            await AddLineAsync(temporaryPurchaseOrderId, new ProformaLineEdit
            {
                ReferenceId = referenceId, WarehouseId = current.WarehouseId, Quantity = current.RequestedQuantity, UnitCost = current.UnitCost, Excluded = true
            }, ct);
        }

        public async Task KeepPurchaseOrderReferenceAsync(int temporaryPurchaseOrderId, int referenceId, CancellationToken ct = default)
        {
            var order = await FindEditableAsync(temporaryPurchaseOrderId, ct);
            var removals = order.Details.Where(d => d.ReferenceId == referenceId && d.LineStatus == "X" && d.IsAddedByUser).ToList();
            if (removals.Count == 0)
                throw new ArgumentException("La referencia no fue retirada desde las variaciones: si es una línea de la proforma, edítela y quite la exclusión.");
            foreach (var line in removals)
            {
                order.Details.Remove(line);
                var total = ProformaReviewRules.TotalValue(order.Details.Select(d => (d.LineStatus, d.RequestedQuantity, d.UnitCost)), order.AdditionalCost);
                await _repository.DeleteLineAsync(temporaryPurchaseOrderId, line.TemporaryPurchaseOrderDetailId, total, ct);
            }
        }

        public Task<string?> GetPreviewHtmlAsync(string fileName, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(fileName) || !_previewer.CanPreview(fileName))
                return Task.FromResult<string?>(null);
            // Trabajo de CPU (OpenXml/NPOI): fuera del hilo del circuito para no bloquear la página.
            return Task.Run<string?>(() =>
            {
                try
                {
                    using var stream = _storage.OpenRead(fileName);
                    return stream == null ? null : _previewer.ToHtml(stream, fileName);
                }
                catch (Exception)
                {
                    return null; // sin vista previa: se ofrece abrir el original y la pestaña "Como se leyó"
                }
            }, ct);
        }

        public async Task<IReadOnlyList<Models.TrackLogs.TrackEntry>> GetHistoryAsync(int temporaryPurchaseOrderId, CancellationToken ct = default) =>
            (await _repository.GetTrackAsync(temporaryPurchaseOrderId, ct))
                .Select(t => new Models.TrackLogs.TrackEntry(t.Id, t.EntityName,
                    t.EntityName == nameof(TemporaryPurchaseOrder) ? "Orden de compra temporal" : "Línea de la orden de compra temporal",
                    t.EntityKey, ToAction(t.Action), t.ModifiedDate, t.ModifierName))
                .ToList();

        private static Models.TrackLogs.TrackAction ToAction(string action) => action switch
        {
            "Added" => Models.TrackLogs.TrackAction.Created,
            "Deleted" => Models.TrackLogs.TrackAction.Deleted,
            _ => Models.TrackLogs.TrackAction.Modified
        };

        public async Task LearnTermAsync(string sourceTerm, string referenceName, CancellationToken ct = default)
        {
            var term = ProformaTextRules.Normalize(sourceTerm);
            if (term.Length == 0 || term.Length > TermMaxLength)
                throw new ArgumentException($"El término debe tener entre 1 y {TermMaxLength} caracteres.");
            if (string.IsNullOrWhiteSpace(referenceName))
                throw new ArgumentException("El nombre de la referencia es requerido.");
            await _catalogRepository.AddDictionaryEntryAsync(term, referenceName.Trim(), ct);
        }

        private async Task ApplyAsync(TemporaryPurchaseOrderDetail detail, ProformaLineEdit edit, int? providerId, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(edit);
            var reference = edit.ReferenceId == null ? null : await _catalogRepository.FindReferenceAsync(edit.ReferenceId.Value, ct)
                            ?? throw new ArgumentException("La referencia seleccionada no existe.");
            var catalogReference = reference == null ? null
                : new ProformaCatalogReference(reference.ReferenceId, reference.ReferenceName, reference.IsActive, providerId == null || reference.ProviderReferences.Any(p => p.ProviderId == providerId));
            var (status, note) = ProformaLineReviewRules.Evaluate(new ProformaLineReviewInput(catalogReference, reference?.Item.IsActive ?? true, edit.Quantity, edit.UnitCost, edit.Excluded));
            if (edit.WarehouseId == null && status != ProformaLineStatus.Excluded)
            {
                status = status == ProformaLineStatus.Identified ? ProformaLineStatus.ToReview : status;
                note = string.Join(" ", new[] { note, "Seleccione la bodega." }.Where(n => n != null));
            }
            detail.ReferenceId = edit.ReferenceId;
            detail.WarehouseId = edit.WarehouseId;
            detail.RequestedQuantity = edit.Quantity;
            detail.UnitCost = edit.UnitCost;
            detail.LineStatus = ((char)status).ToString();
            detail.StatusNote = note;
            detail.ItemReference = reference;
        }

        private async Task<ProformaReviewLine> SaveAsync(TemporaryPurchaseOrder order, TemporaryPurchaseOrderDetail detail, CancellationToken ct)
        {
            var reference = detail.ItemReference;
            detail.ItemReference = null;
            var total = ProformaReviewRules.TotalValue(order.Details.Select(d => (d.LineStatus, d.RequestedQuantity, d.UnitCost)), order.AdditionalCost);
            await _repository.SaveLineAsync(detail, total, ct);
            detail.ItemReference = reference;
            return ToLine(detail, Array.Empty<IReadOnlyList<string>>());
        }

        private async Task<TemporaryPurchaseOrder> FindEditableAsync(int temporaryPurchaseOrderId, CancellationToken ct)
        {
            var order = await _repository.FindAsync(temporaryPurchaseOrderId, ct) ?? throw new ArgumentException("La orden de compra temporal no existe.");
            if (order.Status != TemporaryPurchaseOrderStatusText.Pending)
                throw new ArgumentException("La orden de compra temporal ya fue aprobada o descartada: no se puede modificar.");
            return order;
        }

        /// <summary>OC temporales cargadas antes de guardar el contenido leído: se vuelve a leer el archivo.</summary>
        private IReadOnlyList<IReadOnlyList<string>> ReadRows(string fileName, string originalFileName)
        {
            try
            {
                using var stream = _storage.OpenRead(fileName);
                return stream == null ? Array.Empty<IReadOnlyList<string>>() : _reader.Read(stream, originalFileName).Rows;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Array.Empty<IReadOnlyList<string>>();
            }
        }

        private static ProformaReviewLine ToLine(TemporaryPurchaseOrderDetail d, IReadOnlyList<IReadOnlyList<string>> rows) => new()
        {
            DetailId = d.TemporaryPurchaseOrderDetailId,
            LineNumber = d.LineNumber,
            SourceLines = d.SourceLines,
            SourceRows = d.SourceRows != null ? ProformaTemporaryOrderMapper.ParseRows(d.SourceRows) : ProformaReviewRules.FindRows(d.ReadDescription, rows),
            ReadCode = d.ReadCode,
            ReadReference = d.ReadReference,
            ReadDescription = d.ReadDescription,
            ReadQuantity = d.ReadQuantity,
            ReadUnitCost = d.ReadUnitCost,
            ReadAmount = d.ReadAmount,
            ReferenceId = d.ReferenceId,
            ReferenceText = d.ItemReference == null ? null : $"[{d.ItemReference.Item?.InternalReference}] {d.ItemReference.Item?.ItemName} - {d.ItemReference.ReferenceName}",
            WarehouseId = d.WarehouseId,
            Quantity = d.RequestedQuantity,
            UnitCost = d.UnitCost,
            Status = (ProformaLineStatus)d.LineStatus[0],
            Note = d.StatusNote,
            IsAddedByUser = d.IsAddedByUser,
            IsUserModified = d.IsUserModified
        };
    }
}
