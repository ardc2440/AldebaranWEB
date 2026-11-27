using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.DataAccess.Infraestructure.Repository.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    public class ProformaDictionaryService : IProformaDictionaryService
    {
        public const int MaxLength = 50;
        private readonly IProformaCatalogRepository _repository;

        public ProformaDictionaryService(IProformaCatalogRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public async Task<IReadOnlyList<ProformaDictionaryEntry>> GetAsync(CancellationToken ct = default) =>
            (await _repository.GetDictionaryAsync(ct)).Select(d => new ProformaDictionaryEntry
            {
                Id = d.ProformaReferenceDictionaryId, SourceTerm = d.SourceTerm, ReferenceName = d.ReferenceName, IsActive = d.IsActive, CreationDate = d.CreationDate
            }).ToList();

        public async Task SaveAsync(ProformaDictionaryEntry entry, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(entry);
            var (term, name) = Normalize(entry);
            var error = Validate(term, name);
            if (error != null)
                throw new ArgumentException(error);
            if (entry.IsActive && await _repository.ExistsActiveDictionaryEntryAsync(term, name, entry.Id == 0 ? null : entry.Id, ct))
                throw new ArgumentException($"Ya existe la equivalencia \"{term}\" → \"{name}\".");
            if (entry.Id == 0)
                await _repository.AddDictionaryEntryAsync(term, name, ct);
            else
                await _repository.UpdateDictionaryEntryAsync(entry.Id, term, name, entry.IsActive, ct);
        }

        /// <summary>El término se guarda en minúsculas y sin tildes (como lo compara la lectura); el nombre, tal cual sin espacios extremos.</summary>
        public static (string Term, string Name) Normalize(ProformaDictionaryEntry entry) =>
            (ProformaTextRules.Normalize(entry.SourceTerm), (entry.ReferenceName ?? string.Empty).Trim());

        public static string? Validate(string term, string name)
        {
            if (term.Length == 0 || term.Length > MaxLength)
                return $"El término es requerido (máximo {MaxLength} caracteres).";
            if (name.Length == 0 || name.Length > MaxLength)
                return $"El nombre de la referencia es requerido (máximo {MaxLength} caracteres).";
            return null;
        }
    }
}
