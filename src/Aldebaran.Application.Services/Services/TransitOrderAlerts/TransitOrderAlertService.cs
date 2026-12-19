using Aldebaran.Application.Services.Notificator;
using Aldebaran.Application.Services.Notificator.Model;
using Aldebaran.DataAccess.Entities;
using Aldebaran.DataAccess.Infraestructure.Repository.TransitOrderAlerts;

namespace Aldebaran.Application.Services.TransitOrderAlerts
{
    public class TransitOrderAlertService : ITransitOrderAlertService
    {
        private const int EmailBatch = 50;
        private readonly ITransitOrderAlertRepository _repository;
        private readonly INotificationService _notificationService;

        public TransitOrderAlertService(ITransitOrderAlertRepository repository, INotificationService notificationService)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        }

        public async Task<int> SendPendingEmailsAsync(CancellationToken ct = default)
        {
            var alerts = await _repository.GetPendingEmailAsync(EmailBatch, ct);
            if (alerts.Count == 0)
                return 0;
            var emails = await _repository.GetAssignedEmailsAsync(ct);
            if (emails.Count > 0)
            {
                var message = new MessageModel
                {
                    Header = new MessageModel.EnvelopeHeader { MessageUid = Guid.NewGuid().ToString(), ReceiverUrn = emails.ToArray(), Subject = TransitOrderAlertEmail.ProviderSubject },
                    Body = new MessageModel.EnvelopeBody { Template = TransitOrderAlertEmail.TemplateName }
                };
                await _notificationService.Send(message, TransitOrderAlertEmail.Body(alerts.Select(ToView)), ct);
            }
            // Sin funcionarios asignados también se marcan: la alerta queda en el Tablero y no se reintenta.
            await _repository.MarkEmailSentAsync(alerts.Select(a => a.TransitOrderAlertId).ToList(), DateTime.Now, ct);
            return alerts.Count;
        }

        public async Task<IReadOnlyList<TransitOrderAlertView>> GetPendingForEmployeeAsync(int employeeId, bool isAdministrator, string? search = null, CancellationToken ct = default)
        {
            var views = (await _repository.GetPendingForEmployeeAsync(employeeId, isAdministrator, ct)).Select(ToView).ToList();
            return string.IsNullOrWhiteSpace(search) ? views : views.Where(v => Matches(v, search.Trim())).ToList();
        }

        public Task HideAsync(IReadOnlyCollection<int> transitOrderAlertIds, int employeeId, CancellationToken ct = default) =>
            transitOrderAlertIds.Count == 0 ? Task.CompletedTask : _repository.VisualizeAsync(transitOrderAlertIds, employeeId, ct);

        public static TransitOrderAlertView ToView(TransitOrderAlert alert) => new(
            alert.TransitOrderAlertId, alert.CustomerOrderId, alert.CustomerOrder.OrderNumber, alert.CustomerOrder.Customer.CustomerName,
            alert.AnnulmentType, TransitOrderAlertTexts.AnnulmentType(alert.AnnulmentType), alert.AlertDate, alert.CustomerOrder.EstimatedDeliveryDate,
            alert.Details.OrderBy(d => d.ItemReference.Item.InternalReference).ThenBy(d => d.ItemReference.ReferenceName).Select(d => new TransitOrderAlertReferenceView(
                TransitOrderAlertTexts.Reference(d.ItemReference.Item.InternalReference, d.ItemReference.Item.ItemName, d.ItemReference.ReferenceName),
                d.ReleasedQuantity, d.ResultingAvailable,
                d.PurchaseOrders.OrderBy(p => p.ExpectedReceiptDate).Select(p => new TransitOrderAlertPurchaseOrderView(
                    p.PurchaseOrderId, p.PurchaseOrder.OrderNumber, p.PurchaseOrder.Provider.ProviderName, p.RequestDate, p.ExpectedReceiptDate, p.TransitQuantity)).ToList())).ToList());

        /// <summary>Búsqueda en pedido, cliente, tipo, referencias y OC.</summary>
        public static bool Matches(TransitOrderAlertView alert, string search) =>
            Contains(alert.OrderNumber, search) || Contains(alert.CustomerName, search) || Contains(alert.AnnulmentTypeText, search)
            || alert.References.Any(r => Contains(r.ReferenceText, search) || r.PurchaseOrders.Any(p => Contains(p.OrderNumber, search) || Contains(p.ProviderName, search)));

        private static bool Contains(string? value, string search) => value?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;
    }
}
