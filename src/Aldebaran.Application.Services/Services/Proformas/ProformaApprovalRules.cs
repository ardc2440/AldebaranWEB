using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Línea re-verificada contra Aldebaran al momento de aprobar.</summary>
    public sealed record ProformaApprovalLine(short LineNumber, int? ReferenceId, int? Quantity, decimal? UnitCost, short? WarehouseId, ProformaLineStatus Status, string? Note);

    /// <summary>
    /// Re-verificación completa antes de convertir la OC temporal en OC: datos del encabezado que exige la OC, ninguna
    /// alerta abierta en las líneas (las excluidas no pasan), referencias sin repetir, al menos una línea y total
    /// igual al de la proforma o diferencia aceptada. Devuelve la lista de problemas (vacía = se puede aprobar).
    /// </summary>
    public static class ProformaApprovalRules
    {
        public static IReadOnlyList<string> Verify(ProformaReviewHeader header, decimal? proformaTotal, IReadOnlyList<ProformaApprovalLine> lines)
        {
            ArgumentNullException.ThrowIfNull(header);
            var problems = new List<string>();
            Require(problems, header.ProviderId != null, "Seleccione el proveedor.");
            Require(problems, !string.IsNullOrWhiteSpace(header.ProformaNumber), "Ingrese el número de la proforma.");
            Require(problems, header.RequestDate != null, "Ingrese la fecha de solicitud.");
            Require(problems, header.ExpectedReceiptDate != null, "Ingrese la fecha esperada de recepción.");
            Require(problems, header.ForwarderAgentId is > 0, "Seleccione la transportadora y el agente.");
            Require(problems, header.ShipmentForwarderAgentMethodId != null, "Seleccione el método de envío.");
            var headerError = ProformaReviewRules.ValidateHeader(header);
            if (headerError != null)
                problems.Add(headerError);

            var included = lines.Where(l => l.Status != ProformaLineStatus.Excluded).ToList();
            Require(problems, included.Count > 0, "La orden de compra debe tener al menos una línea.");
            foreach (var line in included.Where(l => l.Status != ProformaLineStatus.Identified))
                problems.Add($"Línea L{line.LineNumber} ({ProformaLineStatusText.Label(line.Status)}): {line.Note}");
            foreach (var repeated in included.Where(l => l.ReferenceId != null).GroupBy(l => l.ReferenceId).Where(g => g.Count() > 1))
                problems.Add($"La misma referencia está en las líneas {string.Join(", ", repeated.Select(l => "L" + l.LineNumber))}: la OC no admite referencias repetidas, únalas o excluya una.");

            var total = ProformaReviewRules.TotalValue(lines.Select(l => (((char)l.Status).ToString(), l.Quantity, l.UnitCost)), header.AdditionalCost);
            if (proformaTotal != null && proformaTotal.Value != total && !header.DifferenceAccepted)
                problems.Add($"El total calculado ({total:N4}) difiere del total de la proforma ({proformaTotal.Value:N4}): corrija las líneas o acepte la diferencia.");
            return problems;
        }

        private static void Require(List<string> problems, bool condition, string message)
        {
            if (!condition)
                problems.Add(message);
        }
    }
}
