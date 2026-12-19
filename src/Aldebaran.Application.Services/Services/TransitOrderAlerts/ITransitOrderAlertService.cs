namespace Aldebaran.Application.Services.TransitOrderAlerts
{
    public interface ITransitOrderAlertService
    {
        Task<IReadOnlyList<TransitOrderAlertView>> GetPendingForEmployeeAsync(int employeeId, bool isAdministrator, string? search = null, CancellationToken ct = default);

        Task HideAsync(IReadOnlyCollection<int> transitOrderAlertIds, int employeeId, CancellationToken ct = default);

        /// <summary>Envía un correo con las alertas nuevas a los funcionarios asignados y las marca como enviadas. Devuelve cuántas envió.</summary>
        Task<int> SendPendingEmailsAsync(CancellationToken ct = default);
    }
}
