using Aldebaran.DataAccess.Entities;
using Aldebaran.DataAccess.Infraestructure.Repository.TransitOrderAlerts;

namespace Aldebaran.Application.Services.TransitOrderAlerts
{
    public class TransitOrderAlertService : ITransitOrderAlertService
    {
        private readonly ITransitOrderAlertRepository _repository;

        public TransitOrderAlertService(ITransitOrderAlertRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public async Task<IReadOnlyList<TransitOrderAlertView>> GetPendingForEmployeeAsync(int employeeId, string? search = null, CancellationToken ct = default)
        {
            var views = (await _repository.GetPendingForEmployeeAsync(employeeId, ct)).Select(ToView).ToList();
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
