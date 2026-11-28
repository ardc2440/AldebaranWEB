using Aldebaran.DataAccess.Entities;
using EntityFrameworkCore.Triggered;

namespace Aldebaran.DataAccess.Core.Triggers.Orders
{
    /// <summary>Pedido cancelado o cerrado: libera el pendiente por atender de cada referencia (solicitado − en proceso − entregado).</summary>
    public class TransitAlertFromOrderAnnulled : IBeforeSaveTrigger<CustomerOrder>
    {
        private readonly AldebaranDbContext _context;
        private readonly TransitOrderAlertBuilder _builder;

        public TransitAlertFromOrderAnnulled(AldebaranDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _builder = new TransitOrderAlertBuilder(context);
        }

        public async Task BeforeSave(ITriggerContext<CustomerOrder> context, CancellationToken cancellationToken)
        {
            if (context.ChangeType != ChangeType.Modified || context.UnmodifiedEntity == null
                || context.UnmodifiedEntity.StatusDocumentTypeId == context.Entity.StatusDocumentTypeId)
                return;

            var status = await _context.StatusDocumentTypes.FindAsync(new object[] { context.Entity.StatusDocumentTypeId }, cancellationToken);
            var type = status == null ? null : TransitOrderAlertRules.AnnulmentTypeForStatus(status.StatusOrder);
            if (type == null)
                return;

            foreach (var detail in context.Entity.CustomerOrderDetails)
                await _builder.AddReleaseAsync(context.Entity.CustomerOrderId, type, detail.ReferenceId,
                    TransitOrderAlertRules.PendingQuantity(detail.RequestedQuantity, detail.ProcessedQuantity, detail.DeliveredQuantity), cancellationToken);
        }
    }
}
