using Aldebaran.Application.Services.TransitOrderAlerts;

namespace Aldebaran.Web.Services.TransitOrderAlerts
{
    /// <summary>Cada minuto envía el correo de las alertas de OC en tránsito nuevas a los funcionarios asignados.</summary>
    public class TransitOrderAlertEmailWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<TransitOrderAlertEmailWorker> _logger;

        public TransitOrderAlertEmailWorker(IServiceScopeFactory scopeFactory, ILogger<TransitOrderAlertEmailWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var sent = await scope.ServiceProvider.GetRequiredService<ITransitOrderAlertService>().SendPendingEmailsAsync(stoppingToken);
                    if (sent > 0)
                        _logger.LogInformation("Correo de alertas de OC en tránsito: {Count} alerta(s)", sent);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Error enviando el correo de alertas de OC en tránsito.");
                }
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }
}
