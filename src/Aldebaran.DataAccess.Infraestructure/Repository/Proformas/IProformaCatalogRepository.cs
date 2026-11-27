using Aldebaran.DataAccess.Entities;

namespace Aldebaran.DataAccess.Infraestructure.Repository.Proformas
{
    /// <summary>Datos de Aldebaran que se usan para validar una proforma.</summary>
    public interface IProformaCatalogRepository
    {
        /// <summary>Equivalencias activas del diccionario de referencias de proformas.</summary>
        Task<IReadOnlyList<ProformaReferenceDictionary>> GetActiveDictionaryAsync(CancellationToken ct = default);

        /// <summary>Artículos cuya referencia interna está en <paramref name="internalReferences"/>, con sus referencias y proveedores.</summary>
        Task<IReadOnlyList<Item>> GetItemsAsync(IReadOnlyCollection<string> internalReferences, CancellationToken ct = default);

        /// <summary>Proveedores (identificador y nombre) para detectar el proveedor de la proforma.</summary>
        Task<IReadOnlyList<(int ProviderId, string ProviderName)>> GetProvidersAsync(CancellationToken ct = default);
    }
}
