using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.DataAccess.Infraestructure.Repository.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    public class TemporaryPurchaseOrderService : ITemporaryPurchaseOrderService
    {
        private readonly ITemporaryPurchaseOrderRepository _repository;

        public TemporaryPurchaseOrderService(ITemporaryPurchaseOrderRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public Task<bool> IsPurchaseOrderFromProformaAsync(int purchaseOrderId, CancellationToken ct = default) =>
            _repository.IsPurchaseOrderFromProformaAsync(purchaseOrderId, ct);

        public async Task<bool> CanModifyPurchaseOrderAsync(int purchaseOrderId, bool hasSpecialProfile, CancellationToken ct = default) =>
            hasSpecialProfile || !await _repository.IsPurchaseOrderFromProformaAsync(purchaseOrderId, ct);

        public async Task<IReadOnlyDictionary<int, ProformaModificationOrigin>> GetModificationOriginsAsync(IReadOnlyCollection<int> modifiedPurchaseOrderIds, CancellationToken ct = default) =>
            (await _repository.GetProformaModificationsAsync(modifiedPurchaseOrderIds, ct))
                .ToDictionary(p => p.Key, p => new ProformaModificationOrigin(p.Value.TemporaryPurchaseOrderId, p.Value.VersionNumber));

        public async Task<IReadOnlyList<TemporaryPurchaseOrderSummary>> SearchAsync(TemporaryPurchaseOrderFilter filter, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(filter);
            if (filter.CreationFrom > filter.CreationTo)
                throw new ArgumentException("La fecha inicial no puede ser mayor que la final.");
            var status = filter.Status == TemporaryPurchaseOrderStatusText.All ? null : filter.Status;
            var rows = await _repository.SearchAsync(status, filter.CreationFrom?.Date, filter.CreationTo?.Date.AddDays(1), ct);
            return rows.Select(r => new TemporaryPurchaseOrderSummary
            {
                TemporaryPurchaseOrderId = r.TemporaryPurchaseOrderId,
                ProviderName = r.ProviderName,
                ProformaNumber = r.ProformaNumber,
                ProformaDate = r.ProformaDate,
                FileName = r.FileName,
                OriginalFileName = r.OriginalFileName,
                CreationDate = r.CreationDate,
                EmployeeName = r.EmployeeName,
                Status = r.Status,
                ProformaTotal = r.ProformaTotal,
                TotalValue = r.TotalValue,
                PurchaseOrderNumber = r.PurchaseOrderNumber,
                VersionNumber = r.VersionNumber,
                AdjustsPurchaseOrderNumber = r.AdjustsPurchaseOrderNumber,
                IdentifiedLines = r.LineCounts.GetValueOrDefault("I"),
                ToReviewLines = r.LineCounts.GetValueOrDefault("R"),
                NotFoundLines = r.LineCounts.GetValueOrDefault("N"),
                BlockedLines = r.LineCounts.GetValueOrDefault("B"),
                ExcludedLines = r.LineCounts.GetValueOrDefault("X")
            }).ToList();
        }
    }
}
