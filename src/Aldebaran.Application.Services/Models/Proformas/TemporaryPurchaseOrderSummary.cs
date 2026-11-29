namespace Aldebaran.Application.Services.Models.Proformas
{
    /// <summary>Filtro de la consulta de proformas cargadas (OC temporales).</summary>
    public sealed class TemporaryPurchaseOrderFilter
    {
        /// <summary>P, A, D o T (todos).</summary>
        public string Status { get; set; } = TemporaryPurchaseOrderStatusText.Pending;
        public DateTime? CreationFrom { get; set; }
        public DateTime? CreationTo { get; set; }
    }

    /// <summary>Fila de la consulta de proformas cargadas.</summary>
    public sealed class TemporaryPurchaseOrderSummary
    {
        public int TemporaryPurchaseOrderId { get; init; }
        public string? ProviderName { get; init; }
        public string? ProformaNumber { get; init; }
        public DateTime? ProformaDate { get; init; }
        public string FileName { get; init; } = null!;
        public string OriginalFileName { get; init; } = null!;
        public DateTime CreationDate { get; init; }
        public string? EmployeeName { get; init; }
        public string Status { get; init; } = null!;
        public decimal? ProformaTotal { get; init; }
        public decimal TotalValue { get; init; }
        public string? PurchaseOrderNumber { get; init; }
        public short VersionNumber { get; init; } = 1;
        public string? AdjustsPurchaseOrderNumber { get; init; }
        public string? VersionText => AdjustsPurchaseOrderNumber == null ? null : $"v{VersionNumber} · ajuste de OC {AdjustsPurchaseOrderNumber}";
        public int IdentifiedLines { get; init; }
        public int ToReviewLines { get; init; }
        public int NotFoundLines { get; init; }
        public int BlockedLines { get; init; }
        public int ExcludedLines { get; init; }
        public int PendingLines => ToReviewLines + NotFoundLines + BlockedLines;
        public string StatusText => TemporaryPurchaseOrderStatusText.Label(Status);
    }

    /// <summary>Estados de la OC temporal: P = Pendiente, A = Aprobada (convertida en OC), D = Descartada.</summary>
    public static class TemporaryPurchaseOrderStatusText
    {
        public const string Pending = "P";
        public const string Approved = "A";
        public const string Discarded = "D";
        public const string All = "T";

        public static readonly IReadOnlyList<(string Value, string Text)> Options = new[]
        {
            (Pending, "Pendientes"), (Approved, "Aprobadas"), (Discarded, "Descartadas"), (All, "Todas")
        };

        public static string Label(string? status) => status switch
        {
            Pending => "Pendiente",
            Approved => "Aprobada",
            Discarded => "Descartada",
            _ => status ?? string.Empty
        };
    }
}
