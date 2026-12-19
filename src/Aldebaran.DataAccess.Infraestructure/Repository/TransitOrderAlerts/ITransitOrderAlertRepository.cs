using Aldebaran.DataAccess.Entities;

namespace Aldebaran.DataAccess.Infraestructure.Repository.TransitOrderAlerts
{
    /// <summary>RQM Alerta de OC en tránsito por pedidos anulados.</summary>
    public interface ITransitOrderAlertRepository
    {
        /// <summary>
        /// Alertas que el funcionario no ha ocultado, si está asignado a la alarma (Alarmas por funcionario, visualizar)
        /// o es administrador (no necesita la asignación).
        /// </summary>
        Task<IReadOnlyList<TransitOrderAlert>> GetPendingForEmployeeAsync(int employeeId, bool isAdministrator, CancellationToken ct = default);

        /// <summary>Oculta las alertas para el funcionario (queda registrado quién y cuándo).</summary>
        Task VisualizeAsync(IReadOnlyCollection<int> transitOrderAlertIds, int employeeId, CancellationToken ct = default);

        /// <summary>Alertas cuyo correo no se ha enviado (EMAIL_SENT_DATE nulo), con su detalle.</summary>
        Task<IReadOnlyList<TransitOrderAlert>> GetPendingEmailAsync(int take, CancellationToken ct = default);

        /// <summary>Correos de los usuarios de los funcionarios asignados a la alarma (Alarmas por funcionario, visualizar).</summary>
        Task<IReadOnlyList<string>> GetAssignedEmailsAsync(CancellationToken ct = default);

        Task MarkEmailSentAsync(IReadOnlyCollection<int> transitOrderAlertIds, DateTime sentDate, CancellationToken ct = default);
    }
}
