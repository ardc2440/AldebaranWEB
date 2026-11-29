using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Administración del diccionario de colores (términos de las proformas → nombres de referencia).</summary>
    public interface IProformaDictionaryService
    {
        Task<IReadOnlyList<ProformaDictionaryEntry>> GetAsync(CancellationToken ct = default);
        /// <summary>Crea (Id = 0) o actualiza la equivalencia. Lanza ArgumentException si no es válida o ya existe.</summary>
        Task SaveAsync(ProformaDictionaryEntry entry, CancellationToken ct = default);
    }
}
