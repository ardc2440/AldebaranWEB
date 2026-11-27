namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Cierre de una OC temporal: re-verificación, aprobación (crea la OC real) o descarte.</summary>
    public interface IProformaApprovalService
    {
        /// <summary>Re-verifica la OC temporal contra Aldebaran; lista vacía = se puede aprobar. Actualiza el estado de las líneas.</summary>
        Task<IReadOnlyList<string>> VerifyAsync(int temporaryPurchaseOrderId, CancellationToken ct = default);

        /// <summary>Crea la OC (estado inicial, igual a la temporal) y deja la temporal Aprobada. Devuelve el id de la OC.
        /// Lanza ArgumentException con los problemas si la re-verificación no pasa.</summary>
        Task<int> ApproveAsync(int temporaryPurchaseOrderId, int employeeId, CancellationToken ct = default);

        /// <summary>Deja la OC temporal Descartada con su motivo; libera el número de proforma.</summary>
        /// <summary>Variaciones de una versión de ajuste: calculadas contra la OC actual (pendiente) o las registradas (aprobada).</summary>
        Task<IReadOnlyList<Models.Proformas.ProformaVariationView>> GetVariationsAsync(int temporaryPurchaseOrderId, CancellationToken ct = default);

        /// <summary>Re-verifica la versión de ajuste y arma la OC tal como quedará. Lanza ArgumentException si hay pendientes,
        /// si la OC ya no está en tránsito o si la proforma no la cambia.</summary>
        Task<Models.Proformas.ProformaAdjustmentPlan> PrepareAdjustmentAsync(int temporaryPurchaseOrderId, CancellationToken ct = default);

        /// <summary>Aplica el ajuste con el flujo de modificación de OC (motivo, pedidos afectados, log, Track), registra las
        /// variaciones y deja la versión Aprobada. Devuelve el id de la modificación (para notificar a los clientes).</summary>
        Task<int> ApplyAdjustmentAsync(int temporaryPurchaseOrderId, Models.Proformas.ProformaAdjustmentPlan plan, Models.Reason reason,
                                       IEnumerable<Models.CustomerOrderAffectedByPurchaseOrderUpdate> ordersAffected, int employeeId, CancellationToken ct = default);

        /// <summary>Versiones cargadas de la proforma de una OC, con sus variaciones.</summary>
        Task<IReadOnlyList<Models.Proformas.ProformaVersionView>> GetVersionsAsync(int purchaseOrderId, CancellationToken ct = default);

        Task DiscardAsync(int temporaryPurchaseOrderId, int employeeId, string reason, CancellationToken ct = default);
    }
}
