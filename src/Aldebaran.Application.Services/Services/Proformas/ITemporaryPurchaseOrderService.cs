using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Consulta de las OC temporales creadas desde proformas.</summary>
    public interface ITemporaryPurchaseOrderService
    {
        Task<IReadOnlyList<TemporaryPurchaseOrderSummary>> SearchAsync(TemporaryPurchaseOrderFilter filter, CancellationToken ct = default);
    }
}
