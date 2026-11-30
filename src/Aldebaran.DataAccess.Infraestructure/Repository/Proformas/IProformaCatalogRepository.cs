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

        /// <summary>
        /// Órdenes de compra del proveedor con ese número de proforma (creadas a mano o desde una proforma), con el orden
        /// del estado (1 Pendiente, 2 Confirmada, 3 Cancelada, 4 Ajuste en aprobación) y su nombre.
        /// </summary>
        Task<IReadOnlyList<(int PurchaseOrderId, string OrderNumber, short StatusOrder, string StatusName)>> GetPurchaseOrdersByProformaAsync(int providerId, string proformaNumber, CancellationToken ct = default);

        /// <summary>Proveedores (identificador y nombre) para detectar el proveedor de la proforma.</summary>
        Task<IReadOnlyList<(int ProviderId, string ProviderName)>> GetProvidersAsync(CancellationToken ct = default);

        /// <summary>Referencias asociadas al proveedor, con su artículo.</summary>
        Task<IReadOnlyList<ItemReference>> GetProviderReferencesAsync(int providerId, CancellationToken ct = default);

        /// <summary>Referencia con su artículo y proveedores, o null.</summary>
        Task<ItemReference?> FindReferenceAsync(int referenceId, CancellationToken ct = default);

        /// <summary>Agrega una equivalencia activa al diccionario si no existe.</summary>
        Task AddDictionaryEntryAsync(string sourceTerm, string referenceName, CancellationToken ct = default);

        /// <summary>Todas las equivalencias del diccionario (activas e inactivas).</summary>
        Task<IReadOnlyList<ProformaReferenceDictionary>> GetDictionaryAsync(CancellationToken ct = default);

        /// <summary>Existe otra equivalencia activa igual (para no duplicar).</summary>
        Task<bool> ExistsActiveDictionaryEntryAsync(string sourceTerm, string referenceName, int? excludeId, CancellationToken ct = default);

        /// <summary>Cambia término, nombre y estado de una equivalencia.</summary>
        Task UpdateDictionaryEntryAsync(int id, string sourceTerm, string referenceName, bool isActive, CancellationToken ct = default);
    }
}
