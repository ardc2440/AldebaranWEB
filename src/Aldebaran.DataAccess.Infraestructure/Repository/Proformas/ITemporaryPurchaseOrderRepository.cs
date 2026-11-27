using Aldebaran.DataAccess.Entities;

namespace Aldebaran.DataAccess.Infraestructure.Repository.Proformas
{
    public interface ITemporaryPurchaseOrderRepository
    {
        /// <summary>Hay una OC temporal no descartada con ese proveedor y número de proforma.</summary>
        Task<bool> ExistsActiveAsync(int providerId, string proformaNumber, CancellationToken ct = default, int? excludeId = null);

        /// <summary>Guarda la OC temporal con su detalle y devuelve el identificador asignado.</summary>
        Task<int> AddAsync(TemporaryPurchaseOrder order, CancellationToken ct = default);

        /// <summary>OC temporal con su proveedor y detalle (referencia y artículo), o null.</summary>
        Task<TemporaryPurchaseOrder?> FindAsync(int temporaryPurchaseOrderId, CancellationToken ct = default);

        /// <summary>OC temporales por estado (null = todos) y fecha de cargue [desde, hasta), las más recientes primero.</summary>
        /// <summary>Actualiza los datos editables del encabezado (proveedor, proforma, fechas, transporte, costos adicionales, total).</summary>
        Task UpdateHeaderAsync(TemporaryPurchaseOrder values, CancellationToken ct = default);

        /// <summary>Agrega o actualiza una línea y el total calculado del encabezado, en una sola transacción.</summary>
        Task SaveLineAsync(TemporaryPurchaseOrderDetail line, decimal totalValue, CancellationToken ct = default);

        /// <summary>Cierra la OC temporal: A (aprobada, con la OC creada) o D (descartada, con motivo).</summary>
        Task CloseAsync(int temporaryPurchaseOrderId, string status, int? purchaseOrderId, int employeeId, string? reason, CancellationToken ct = default);

        /// <summary>Movimientos del Track de la OC temporal y de sus líneas, del más reciente al más antiguo.</summary>
        Task<IReadOnlyList<(long Id, string EntityName, string EntityKey, string Action, DateTime ModifiedDate, string ModifierName)>> GetTrackAsync(int temporaryPurchaseOrderId, CancellationToken ct = default);

        /// <summary>La OC se creó desde una proforma (OC temporal aprobada).</summary>
        Task<bool> IsPurchaseOrderFromProformaAsync(int purchaseOrderId, CancellationToken ct = default);

        Task<IReadOnlyList<TemporaryPurchaseOrderRow>> SearchAsync(string? status, DateTime? from, DateTime? toExclusive, CancellationToken ct = default);
    }
}
