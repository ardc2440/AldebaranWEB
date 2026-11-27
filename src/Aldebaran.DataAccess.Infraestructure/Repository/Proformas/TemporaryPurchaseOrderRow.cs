namespace Aldebaran.DataAccess.Infraestructure.Repository.Proformas
{
    /// <summary>Fila de la consulta de OC temporales con los nombres resueltos y el conteo de líneas por estado.</summary>
    public sealed class TemporaryPurchaseOrderRow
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
        public IReadOnlyDictionary<string, int> LineCounts { get; init; } = new Dictionary<string, int>();
    }
}
