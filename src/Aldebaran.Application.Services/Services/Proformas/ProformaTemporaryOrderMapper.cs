using Aldebaran.Application.Services.Models.Proformas;
using System.Text.Json;
using Aldebaran.DataAccess.Entities;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// Arma la OC temporal a partir de la proforma validada. Los datos del encabezado se guardan dos veces: como
    /// valor vigente y como valor leído (READ_*), para marcar después lo que el usuario cambie. Cada línea conserva lo
    /// leído (código, texto, cantidad, costo y valor) y lo resuelto (referencia, bodega, cantidad entera y costo).
    /// </summary>
    public static class ProformaTemporaryOrderMapper
    {
        public const string PendingStatus = "P";
        private const int NoteMaxLength = 500;

        public static TemporaryPurchaseOrder Map(ProformaValidationResult validation, string fileName, string originalFileName,
                                                 short defaultWarehouseId, int employeeId, DateTime now)
        {
            var reading = validation.Reading;
            var order = new TemporaryPurchaseOrder
            {
                FileName = fileName,
                OriginalFileName = Truncate(originalFileName, 255)!,
                ProviderId = reading.ProviderId,
                ReadProviderId = reading.HasEnteredHeader ? reading.ReadProviderId : reading.ProviderId,
                ProformaNumber = Truncate(reading.ProformaNumber, 20),
                ReadProformaNumber = Truncate(reading.HasEnteredHeader ? reading.ReadProformaNumber : reading.ProformaNumber, 20),
                ProformaDate = reading.ProformaDate,
                ReadContent = SerializeRows(reading.Rows),
                ReadProformaDate = reading.ProformaDate,
                RequestDate = now.Date,
                ProformaTotal = reading.ProformaTotal is >= 0 ? reading.ProformaTotal : null,
                AdditionalCost = 0,
                TotalValue = ProformaHeaderValidator.CalculatedTotal(validation.Lines),
                Status = PendingStatus,
                EmployeeId = employeeId,
                CreationDate = now
            };
            short number = 0;
            foreach (var line in validation.Lines)
                order.Details.Add(MapLine(line, ++number, defaultWarehouseId));
            return order;
        }

        private static TemporaryPurchaseOrderDetail MapLine(ProformaValidatedLine line, short number, short warehouseId) => new()
        {
            LineNumber = number,
            SourceLines = Truncate(string.Join(", ", line.SourceLines), 100),
            SourceRows = Truncate(string.Join(",", line.SourceRows.Distinct().OrderBy(r => r)), 200),
            ReadCode = Truncate(line.Read.Code, 50),
            ReadReference = Truncate(line.Read.ReferenceText, 100),
            ReadDescription = Truncate(line.Read.Description, 500),
            ReadQuantity = line.Quantity,
            ReadUnitCost = line.UnitCost,
            ReadAmount = decimal.Round(line.Quantity * line.UnitCost, PurchaseOrderCostRules.TotalDecimals),
            ReferenceId = line.ReferenceId,
            WarehouseId = warehouseId,
            RequestedQuantity = line.Quantity > 0 && line.Quantity == Math.Floor(line.Quantity) && line.Quantity <= int.MaxValue ? (int)line.Quantity : null,
            UnitCost = line.UnitCost >= 0 && PurchaseOrderCostRules.HasValidDecimals(line.UnitCost) ? line.UnitCost : null,
            LineStatus = ((char)line.Status).ToString(),
            StatusNote = Truncate(line.Note, NoteMaxLength),
            IsAddedByUser = false
        };

        /// <summary>Filas leídas en JSON (lista de listas de celdas).</summary>
        public static string SerializeRows(IReadOnlyList<IReadOnlyList<string>> rows) => JsonSerializer.Serialize(rows);

        public static IReadOnlyList<IReadOnlyList<string>> DeserializeRows(string? json) =>
            string.IsNullOrWhiteSpace(json) ? Array.Empty<IReadOnlyList<string>>() : JsonSerializer.Deserialize<List<List<string>>>(json)!.Select(r => (IReadOnlyList<string>)r).ToList();

        /// <summary>"3,4" → [3, 4].</summary>
        public static IReadOnlyList<int> ParseRows(string? rows) =>
            string.IsNullOrWhiteSpace(rows) ? Array.Empty<int>() : rows.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(r => int.Parse(r.Trim())).ToList();

        private static string? Truncate(string? value, int max) =>
            value == null ? null : value.Length <= max ? value : value[..(max - 1)] + "…";
    }
}
