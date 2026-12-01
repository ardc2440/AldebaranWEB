using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.DataAccess.Infraestructure.Repository.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    public class ProformaLoadService : IProformaLoadService
    {
        private readonly IProformaDocumentReader _reader;
        private readonly IProformaFileStorage _storage;
        private readonly IProformaCatalogRepository _catalogRepository;
        private readonly IProformaValidationService _validationService;
        private readonly IProformaSettingsService _settingsService;
        private readonly ITemporaryPurchaseOrderRepository _temporaryRepository;
        private readonly IPurchaseOrderService _purchaseOrderService;
        private readonly IPurchaseOrderDetailService _purchaseOrderDetailService;

        public ProformaLoadService(IProformaDocumentReader reader, IProformaFileStorage storage, IProformaCatalogRepository catalogRepository,
                                   IProformaValidationService validationService, IProformaSettingsService settingsService,
                                   ITemporaryPurchaseOrderRepository temporaryRepository, IPurchaseOrderService purchaseOrderService,
                                   IPurchaseOrderDetailService purchaseOrderDetailService)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _catalogRepository = catalogRepository ?? throw new ArgumentNullException(nameof(catalogRepository));
            _validationService = validationService ?? throw new ArgumentNullException(nameof(validationService));
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _temporaryRepository = temporaryRepository ?? throw new ArgumentNullException(nameof(temporaryRepository));
            _purchaseOrderService = purchaseOrderService ?? throw new ArgumentNullException(nameof(purchaseOrderService));
            _purchaseOrderDetailService = purchaseOrderDetailService ?? throw new ArgumentNullException(nameof(purchaseOrderDetailService));
        }

        public async Task<IReadOnlyList<ProformaProvider>> GetProvidersAsync(CancellationToken ct = default) =>
            (await _catalogRepository.GetProvidersAsync(ct)).Select(p => new ProformaProvider(p.ProviderId, p.ProviderName))
                .OrderBy(p => p.ProviderName).ToList();

        public async Task<ProformaLoadResult> LoadAsync(Stream content, string originalFileName, int employeeId, int providerId, string proformaNumber, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(content);
            var enteredError = ProformaEnteredHeaderRules.Validate(providerId, proformaNumber);
            if (enteredError != null)
                throw new ArgumentException(enteredError);
            using var buffer = await CopyAsync(content, ct);
            var error = ProformaFileRules.Validate(originalFileName, buffer.Length, buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, ProformaFileRules.SignatureLength)));
            if (error != null)
                throw new ArgumentException(error);

            var providers = (await _catalogRepository.GetProvidersAsync(ct)).Select(p => new ProformaProvider(p.ProviderId, p.ProviderName)).ToList();
            var reading = await InterpretAsync(buffer, originalFileName, providers, ct);
            string? NameOf(int? id) => providers.FirstOrDefault(p => p.ProviderId == id)?.ProviderName;
            var enteredAlerts = ProformaEnteredHeaderRules.Apply(reading, providerId, proformaNumber, NameOf);
            var providerName = NameOf(reading.ProviderId);
            var decision = await DecideAsync(reading, ct);
            var validation = await _validationService.ValidateAsync(reading, decision.IsDuplicate, ct);
            validation.HeaderAlerts.InsertRange(0, enteredAlerts);
            var calculated = ProformaHeaderValidator.CalculatedTotal(validation.Lines);
            if (decision.IsDuplicate)
                return new ProformaLoadResult { IsDuplicate = true, DuplicateReason = decision.Reason, Validation = validation, CalculatedTotal = calculated, ProviderName = providerName };

            var settings = await _settingsService.GetAsync(ct);
            var order = ProformaTemporaryOrderMapper.Map(validation, string.Empty, originalFileName, (short)settings.DefaultWarehouseId, employeeId, DateTime.Now);
            if (decision.IsAdjustment)
            {
                await PrepareAdjustmentAsync(order, decision, ct);
                // Si la proforma no cambia la OC no se crea la versión (se descarta, no se aplica).
                if (await HasNothingToAdjustAsync(order, ct))
                    return new ProformaLoadResult { IsDuplicate = true, DuplicateReason = ProformaAdjustmentRules.NothingToAdjustReason(decision.AdjustsPurchaseOrderNumber),
                                                    Validation = validation, CalculatedTotal = calculated, ProviderName = providerName };
            }
            buffer.Position = 0;
            order.FileName = await _storage.SaveAsync(buffer, originalFileName, ct);
            var fileName = order.FileName;
            var id = await _temporaryRepository.AddAsync(order, ct);
            return new ProformaLoadResult
            {
                TemporaryPurchaseOrderId = id, FileName = fileName, Validation = validation, CalculatedTotal = calculated, ProviderName = providerName,
                AdjustsPurchaseOrderNumber = decision.AdjustsPurchaseOrderNumber, VersionNumber = decision.VersionNumber
            };
        }

        /// <summary>
        /// Cargas anteriores de la proforma (Decide) y, si es nueva, la OC que ya exista con ese número de proforma
        /// (p. ej. creada a mano): la proforma la ajusta si está Pendiente.
        /// </summary>
        private async Task<ProformaLoadDecision> DecideAsync(ProformaReading reading, CancellationToken ct)
        {
            if (reading.ProviderId == null || string.IsNullOrWhiteSpace(reading.ProformaNumber))
                return ProformaLoadDecision.New;
            var versions = await _temporaryRepository.GetProformaVersionsAsync(reading.ProviderId.Value, reading.ProformaNumber!, ct);
            var decision = ProformaAdjustmentRules.Decide(versions);
            if (decision != ProformaLoadDecision.New)
                return decision;
            var purchaseOrders = await _catalogRepository.GetPurchaseOrdersByProformaAsync(reading.ProviderId.Value, reading.ProformaNumber!, ct);
            return ProformaAdjustmentRules.DecideExistingPurchaseOrder(purchaseOrders, versions);
        }

        private async Task<bool> HasNothingToAdjustAsync(DataAccess.Entities.TemporaryPurchaseOrder order, CancellationToken ct)
        {
            var purchaseOrder = await _purchaseOrderService.FindAsync(order.AdjustsPurchaseOrderId!.Value, ct);
            if (purchaseOrder == null)
                return false;
            var details = await _purchaseOrderDetailService.GetByPurchaseOrderIdAsync(purchaseOrder.PurchaseOrderId, ct);
            var proformaLines = order.Details.Where(d => d.LineStatus == "I" && d.ReferenceId != null && d.RequestedQuantity != null && d.UnitCost != null)
                .Select(d => new ProformaComparableLine(d.ReferenceId!.Value, d.RequestedQuantity!.Value, d.UnitCost!.Value))
                .GroupBy(l => l.ReferenceId).Select(g => g.First()).ToList();
            var manual = ProformaAdjustmentRules.IsManualPurchaseOrder(await _temporaryRepository.GetPurchaseOrderVersionsAsync(purchaseOrder.PurchaseOrderId, ct), purchaseOrder.PurchaseOrderId);
            var variations = ProformaAdjustmentComparer.Compare(
                details.Select(d => new ProformaComparableLine(d.ReferenceId, d.RequestedQuantity, d.UnitCost)).ToList(), proformaLines,
                purchaseOrder.AdditionalCost, order.AdditionalCost, manual);
            return ProformaAdjustmentRules.HasNothingToAdjust(variations, order.Details.Select(d => d.LineStatus));
        }

        /// <summary>Versión de ajuste: se liga a la OC y toma de ella los datos de transporte y fechas (el usuario puede cambiarlos).</summary>
        private async Task PrepareAdjustmentAsync(DataAccess.Entities.TemporaryPurchaseOrder order, ProformaLoadDecision decision, CancellationToken ct)
        {
            order.AdjustsPurchaseOrderId = decision.AdjustsPurchaseOrderId;
            order.VersionNumber = decision.VersionNumber;
            var purchaseOrder = await _purchaseOrderService.FindAsync(decision.AdjustsPurchaseOrderId!.Value, ct);
            if (purchaseOrder == null)
                return;
            order.RequestDate = purchaseOrder.RequestDate;
            order.ExpectedReceiptDate = purchaseOrder.ExpectedReceiptDate;
            order.ForwarderAgentId = purchaseOrder.ForwarderAgentId;
            order.ShipmentForwarderAgentMethodId = purchaseOrder.ShipmentForwarderAgentMethodId;
            order.ImportNumber = purchaseOrder.ImportNumber;
            order.EmbarkationPort = purchaseOrder.EmbarkationPort;
        }

        private async Task<ProformaReading> InterpretAsync(MemoryStream buffer, string originalFileName, IReadOnlyList<ProformaProvider> providers, CancellationToken ct)
        {
            ProformaDocument document;
            try
            {
                buffer.Position = 0;
                document = _reader.Read(buffer, originalFileName);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new ArgumentException("No se pudo leer el archivo de la proforma. Verifique que no esté dañado ni protegido con contraseña.", ex);
            }
            var dictionary = await _validationService.GetDictionaryAsync(ct);
            return ProformaInterpreter.Interpret(document, providers, term => dictionary.ContainsKey(ProformaTextRules.Normalize(term)));
        }

        private static async Task<MemoryStream> CopyAsync(Stream content, CancellationToken ct)
        {
            var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, ct);
            if (buffer.Length > ProformaFileRules.MaxBytes)
                throw new ArgumentException($"El archivo debe pesar máximo {ProformaFileRules.MaxBytes / 1024 / 1024} MB.");
            return buffer;
        }
    }
}
