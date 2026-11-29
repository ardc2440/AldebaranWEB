using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.DataAccess.Entities;
using Aldebaran.DataAccess.Infraestructure.Repository.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    public class ProformaValidationService : IProformaValidationService
    {
        private readonly IProformaCatalogRepository _catalogRepository;

        public ProformaValidationService(IProformaCatalogRepository catalogRepository)
        {
            _catalogRepository = catalogRepository ?? throw new ArgumentNullException(nameof(catalogRepository));
        }

        public async Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> GetDictionaryAsync(CancellationToken ct = default)
        {
            var entries = await _catalogRepository.GetActiveDictionaryAsync(ct);
            return BuildDictionary(entries.Select(e => (e.SourceTerm, e.ReferenceName)));
        }

        public async Task<ProformaValidationResult> ValidateAsync(ProformaReading reading, bool isDuplicate, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(reading);
            var dictionary = await GetDictionaryAsync(ct);
            var codes = reading.Lines.Where(l => l.Code != null).Select(l => l.Code!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var items = (await _catalogRepository.GetItemsAsync(codes, ct))
                .GroupBy(i => i.InternalReference.Trim().ToUpperInvariant())
                .ToDictionary(g => g.Key, g => ToCatalogItem(g.First(), reading.ProviderId));

            var validated = reading.Lines
                .Select(l => ProformaLineValidator.Validate(l, l.Code == null ? null : items.GetValueOrDefault(l.Code.ToUpperInvariant()), dictionary))
                .ToList();
            var result = new ProformaValidationResult { Reading = reading };
            result.Lines.AddRange(ProformaConsolidator.Consolidate(validated));
            result.HeaderAlerts.AddRange(ProformaHeaderValidator.Validate(reading, result.Lines, isDuplicate));
            return result;
        }

        /// <summary>Agrupa las equivalencias por término normalizado (un término puede tener varios nombres).</summary>
        public static IReadOnlyDictionary<string, IReadOnlyList<string>> BuildDictionary(IEnumerable<(string Term, string ReferenceName)> entries) =>
            entries.GroupBy(e => ProformaTextRules.Normalize(e.Term))
                   .Where(g => g.Key.Length > 0)
                   .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(e => e.ReferenceName.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList());

        /// <summary>Sin proveedor identificado no se exige la asociación referencia-proveedor (ya hay alerta de encabezado).</summary>
        public static ProformaCatalogItem ToCatalogItem(Item item, int? providerId) =>
            new(item.ItemId, item.InternalReference, item.ItemName, item.IsActive,
                item.ItemReferences.Select(r => new ProformaCatalogReference(r.ReferenceId, r.ReferenceName, r.IsActive,
                    providerId == null || r.ProviderReferences.Any(p => p.ProviderId == providerId))).ToList());
    }
}
