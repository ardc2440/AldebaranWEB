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

        /// <summary>
        /// La versión no cambia nada de la OC: sin variaciones y sin líneas por resolver (todas identificadas o excluidas).
        /// Con líneas por revisar no se decide aún, porque al corregirlas pueden aparecer variaciones.
        /// </summary>
        public static bool HasNothingToAdjust(IReadOnlyCollection<ProformaVariation> variations, IEnumerable<string> lineStatuses) =>
            variations.Count == 0 && lineStatuses.All(s => s == "I" || s == "X");

        public static string NothingToAdjustReason(string? purchaseOrderNumber) =>
            $"La proforma no cambia la orden de compra {purchaseOrderNumber}: no hay nada que ajustar.";

        public static ProformaLoadDecision Decide(IReadOnlyList<ProformaVersionRow> versions)
        {
            ArgumentNullException.ThrowIfNull(versions);
            var pending = versions.FirstOrDefault(v => v.Status == "P");
            if (pending != null)
                return new ProformaLoadDecision(true, $"La proforma ya está cargada y pendiente de revisión (OC temporal N° {pending.TemporaryPurchaseOrderId}).", null, null, 0);

            var initial = versions.FirstOrDefault(v => v.Status == "A" && v.AdjustsPurchaseOrderId == null && v.PurchaseOrderId != null);
            if (initial == null)
                return ProformaLoadDecision.New;

            // Las descartadas también cuentan: cada carga conserva su número en la historia de versiones.
            var next = (short)(versions.Max(v => v.VersionNumber) + 1);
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
