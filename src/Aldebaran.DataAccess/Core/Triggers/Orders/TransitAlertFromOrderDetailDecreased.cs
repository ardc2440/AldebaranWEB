using Aldebaran.DataAccess.Entities;
using EntityFrameworkCore.Triggered;
using Microsoft.Extensions.Logging;

namespace Aldebaran.DataAccess.Core.Triggers.Orders
{
    /// <summary>Modificación del pedido: disminución de cantidad, cambio de referencia (libera la anterior) o línea eliminada.</summary>
    public class TransitAlertFromOrderDetailDecreased : IBeforeSaveTrigger<CustomerOrderDetail>
    {
        private readonly TransitOrderAlertBuilder _builder;

        public TransitAlertFromOrderDetailDecreased(AldebaranDbContext context, TransitOrderAlertSettings? settings = null, ILogger<TransitAlertFromOrderDetailDecreased>? logger = null)
        {
            _builder = new TransitOrderAlertBuilder(context ?? throw new ArgumentNullException(nameof(context)), settings, logger);
        }

        public async Task BeforeSave(ITriggerContext<CustomerOrderDetail> context, CancellationToken cancellationToken)
        {
            var detail = context.Entity;
            if (context.ChangeType == ChangeType.Deleted)
            {
                await _builder.AddReleaseAsync(detail.CustomerOrderId, TransitOrderAlertRules.Decrease, detail.ReferenceId,
                    TransitOrderAlertRules.PendingQuantity(detail.RequestedQuantity, detail.ProcessedQuantity, detail.DeliveredQuantity), cancellationToken);
                return;
            }
            if (context.ChangeType != ChangeType.Modified || context.UnmodifiedEntity == null)
                return;

            var before = context.UnmodifiedEntity;
            var released = before.ReferenceId != detail.ReferenceId
                ? TransitOrderAlertRules.PendingQuantity(before.RequestedQuantity, before.ProcessedQuantity, before.DeliveredQuantity)
                : TransitOrderAlertRules.DecreasedQuantity(before.RequestedQuantity, detail.RequestedQuantity, before.ProcessedQuantity, before.DeliveredQuantity);
            await _builder.AddReleaseAsync(detail.CustomerOrderId, TransitOrderAlertRules.Decrease, before.ReferenceId, released, cancellationToken);
        }
    }
}
