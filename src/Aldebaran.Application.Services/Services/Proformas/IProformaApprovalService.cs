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
        Task DiscardAsync(int temporaryPurchaseOrderId, int employeeId, string reason, CancellationToken ct = default);
    }
}
