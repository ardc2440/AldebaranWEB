using Aldebaran.DataAccess.Infraestructure.Repository.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Qué hacer al cargar una proforma (proveedor + número) según sus versiones anteriores.</summary>
    public sealed record ProformaLoadDecision(bool IsDuplicate, string? Reason, int? AdjustsPurchaseOrderId, string? AdjustsPurchaseOrderNumber, short VersionNumber)
    {
        public bool IsAdjustment => AdjustsPurchaseOrderId != null;
        public static readonly ProformaLoadDecision New = new(false, null, null, null, 1);
    }

    /// <summary>
    /// Control de cambios 001: una proforma ya convertida en OC se puede volver a cargar como ajuste mientras la OC esté
    /// Pendiente (en tránsito). Un solo cargue pendiente por proforma; OC confirmada, cancelada o con un ajuste en
    /// aprobación no admiten ajuste. Las versiones descartadas no cuentan.
    /// </summary>
    public static class ProformaAdjustmentRules
    {
        public const int PendingStatusOrder = 1;

        public static ProformaLoadDecision Decide(IReadOnlyList<ProformaVersionRow> versions)
        {
            ArgumentNullException.ThrowIfNull(versions);
            var pending = versions.FirstOrDefault(v => v.Status == "P");
            if (pending != null)
                return new ProformaLoadDecision(true, $"La proforma ya está cargada y pendiente de revisión (OC temporal N° {pending.TemporaryPurchaseOrderId}).", null, null, 0);

            var initial = versions.FirstOrDefault(v => v.Status == "A" && v.AdjustsPurchaseOrderId == null && v.PurchaseOrderId != null);
            if (initial == null)
                return ProformaLoadDecision.New;

            var next = (short)(versions.Where(v => v.Status != "D").Max(v => v.VersionNumber) + 1);
            return initial.PurchaseOrderStatusOrder switch
            {
                PendingStatusOrder => new ProformaLoadDecision(false, null, initial.PurchaseOrderId, initial.PurchaseOrderNumber, next),
                null => new ProformaLoadDecision(true, "La orden de compra de esta proforma ya no existe.", null, null, 0),
                _ => new ProformaLoadDecision(true, $"La proforma ya se convirtió en la orden de compra {initial.PurchaseOrderNumber}, que está " +
                        $"{initial.PurchaseOrderStatusName?.ToLowerInvariant()}: no admite ajuste.", null, null, 0)
            };
        }
    }
}
