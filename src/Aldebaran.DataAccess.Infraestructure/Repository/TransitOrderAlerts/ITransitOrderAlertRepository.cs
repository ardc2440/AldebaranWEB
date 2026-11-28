using Aldebaran.DataAccess.Entities;

namespace Aldebaran.DataAccess.Infraestructure.Repository.TransitOrderAlerts
{
    /// <summary>RQM Alerta de OC en tránsito por pedidos anulados.</summary>
    public interface ITransitOrderAlertRepository
    {
        /// <summary>Alertas que el funcionario no ha ocultado, si está asignado a la alarma (Alarmas por funcionario, visualizar).</summary>
        Task<IReadOnlyList<TransitOrderAlert>> GetPendingForEmployeeAsync(int employeeId, CancellationToken ct = default);

        /// <summary>Oculta las alertas para el funcionario (queda registrado quién y cuándo).</summary>
        Task VisualizeAsync(IReadOnlyCollection<int> transitOrderAlertIds, int employeeId, CancellationToken ct = default);
    }
}
