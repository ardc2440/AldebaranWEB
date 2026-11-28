namespace Aldebaran.Application.Services.TransitOrderAlerts
{
    public interface ITransitOrderAlertService
    {
        Task<IReadOnlyList<TransitOrderAlertView>> GetPendingForEmployeeAsync(int employeeId, string? search = null, CancellationToken ct = default);

        Task HideAsync(IReadOnlyCollection<int> transitOrderAlertIds, int employeeId, CancellationToken ct = default);
    }
}
