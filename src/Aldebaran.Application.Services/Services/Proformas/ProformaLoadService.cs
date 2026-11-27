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

        public ProformaLoadService(IProformaDocumentReader reader, IProformaFileStorage storage, IProformaCatalogRepository catalogRepository,
                                   IProformaValidationService validationService, IProformaSettingsService settingsService,
                                   ITemporaryPurchaseOrderRepository temporaryRepository)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _catalogRepository = catalogRepository ?? throw new ArgumentNullException(nameof(catalogRepository));
            _validationService = validationService ?? throw new ArgumentNullException(nameof(validationService));
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _temporaryRepository = temporaryRepository ?? throw new ArgumentNullException(nameof(temporaryRepository));
        }

        public async Task<ProformaLoadResult> LoadAsync(Stream content, string originalFileName, int employeeId, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(content);
            using var buffer = await CopyAsync(content, ct);
            var error = ProformaFileRules.Validate(originalFileName, buffer.Length, buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, ProformaFileRules.SignatureLength)));
            if (error != null)
                throw new ArgumentException(error);

            var providers = (await _catalogRepository.GetProvidersAsync(ct)).Select(p => new ProformaProvider(p.ProviderId, p.ProviderName)).ToList();
            var reading = await InterpretAsync(buffer, originalFileName, providers, ct);
            var providerName = providers.FirstOrDefault(p => p.ProviderId == reading.ProviderId)?.ProviderName;
            var isDuplicate = reading.ProviderId != null && !string.IsNullOrWhiteSpace(reading.ProformaNumber)
                              && await _temporaryRepository.ExistsActiveAsync(reading.ProviderId.Value, reading.ProformaNumber!, ct);
            var validation = await _validationService.ValidateAsync(reading, isDuplicate, ct);
            var calculated = ProformaHeaderValidator.CalculatedTotal(validation.Lines);
            if (isDuplicate)
                return new ProformaLoadResult { IsDuplicate = true, Validation = validation, CalculatedTotal = calculated, ProviderName = providerName };

            buffer.Position = 0;
            var fileName = await _storage.SaveAsync(buffer, originalFileName, ct);
            var settings = await _settingsService.GetAsync(ct);
            var order = ProformaTemporaryOrderMapper.Map(validation, fileName, originalFileName, (short)settings.DefaultWarehouseId, employeeId, DateTime.Now);
            var id = await _temporaryRepository.AddAsync(order, ct);
            return new ProformaLoadResult { TemporaryPurchaseOrderId = id, FileName = fileName, Validation = validation, CalculatedTotal = calculated, ProviderName = providerName };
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
