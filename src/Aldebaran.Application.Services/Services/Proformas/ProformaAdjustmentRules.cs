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
            ProformaAdjustmentComparer.Changes(variations).Count == 0 && lineStatuses.All(s => s == "I" || s == "X");

        /// <summary>La OC se creó a mano: no tiene una carga inicial de proforma aprobada que la haya creado.</summary>
        public static bool IsManualPurchaseOrder(IEnumerable<ProformaVersionRow> purchaseOrderVersions, int purchaseOrderId) =>
            !purchaseOrderVersions.Any(v => v.Status == "A" && v.AdjustsPurchaseOrderId == null && v.PurchaseOrderId == purchaseOrderId);

        /// <summary>Referencias que el usuario decidió retirar de la OC: tienen solo líneas excluidas (ninguna identificada).</summary>
        public static IReadOnlyCollection<int> RemovedReferenceIds(IEnumerable<(int? ReferenceId, string LineStatus)> lines)
        {
            var list = lines.Where(l => l.ReferenceId != null).ToList();
            var identified = list.Where(l => l.LineStatus == "I").Select(l => l.ReferenceId!.Value).ToHashSet();
            return list.Where(l => l.LineStatus == "X" && !identified.Contains(l.ReferenceId!.Value)).Select(l => l.ReferenceId!.Value).Distinct().ToList();
        }

        public const int CancelledStatusOrder = 3;

        /// <summary>
        /// Proforma sin una carga inicial aprobada (Decide = nueva): se busca si ya existe una OC del proveedor con ese número
        /// de proforma, p. ej. creada a mano y en tránsito sin precios (RQM 2026-11-30).
        /// - Ninguna OC, o solo canceladas: carga nueva (la OC cancelada es como si no existiera).
        /// - Una sola OC Pendiente: la proforma se carga como ajuste de esa OC (precios, cantidades, referencias y costos adicionales,
        ///   con el flujo de modificación de la OC). La versión sigue la numeración de las cargas anteriores de la proforma.
        /// - OC confirmada o con un ajuste en aprobación: se rechaza, la actualización ya no aplica.
        /// - Más de una OC no cancelada con ese número: se rechaza para no ajustar la equivocada.
        /// </summary>
        public static ProformaLoadDecision DecideExistingPurchaseOrder(IReadOnlyList<(int PurchaseOrderId, string OrderNumber, short StatusOrder, string StatusName)> purchaseOrders,
            IReadOnlyList<ProformaVersionRow> versions)
        {
            ArgumentNullException.ThrowIfNull(purchaseOrders);
            ArgumentNullException.ThrowIfNull(versions);
            var active = purchaseOrders.Where(o => o.StatusOrder != CancelledStatusOrder).ToList();
            if (active.Count == 0)
                return ProformaLoadDecision.New;
            if (active.Count > 1)
                return new ProformaLoadDecision(true, $"El proveedor tiene varias órdenes de compra con este número de proforma ({string.Join(", ", active.Select(o => o.OrderNumber))}): " +
                    "no se puede saber cuál actualizar. Corrija el número de proforma en las órdenes de compra.", null, null, 0);
            var order = active[0];
            if (order.StatusOrder != PendingStatusOrder)
                return new ProformaLoadDecision(true, $"La orden de compra {order.OrderNumber} de esta proforma está {order.StatusName?.ToLowerInvariant()}: " +
                    "ya no admite actualización desde la proforma.", null, null, 0);
            var next = (short)(versions.Count == 0 ? 1 : versions.Max(v => v.VersionNumber) + 1);
            return new ProformaLoadDecision(false, null, order.PurchaseOrderId, order.OrderNumber, next);
        }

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
