using System.Globalization;
using Aldebaran.Application.Services.Models.Proformas;
using NPOI.SS.UserModel;

namespace Aldebaran.Infraestructure.Documents.Proformas
{
    /// <summary>Lee proformas en Excel 97-2003 (.xls) y moderno (.xlsx) con NPOI, celda por celda y todas las hojas.</summary>
    public static class ExcelProformaReader
    {
        public static ProformaDocument Read(Stream content)
        {
            using var workbook = WorkbookFactory.Create(content);
            var formatter = new DataFormatter(CultureInfo.InvariantCulture);
            var rows = new List<IReadOnlyList<string>>();
            for (var s = 0; s < workbook.NumberOfSheets; s++)
            {
                var sheet = workbook.GetSheetAt(s);
                for (var r = sheet.FirstRowNum; r <= sheet.LastRowNum; r++)
                {
                    var row = sheet.GetRow(r);
                    if (row == null)
                        continue;
                    var cells = row.Cells.Select(c => CellText(c, formatter)).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t!.Trim()).ToList();
                    if (cells.Count > 0)
                        rows.Add(cells);
                }
            }
            return new ProformaDocument("Excel", rows.Select(r => string.Join(" | ", r)).ToList(), rows);
        }

        private static string? CellText(ICell cell, DataFormatter formatter)
        {
            try
            {
                return cell.CellType switch
                {
                    // Valor numérico exacto (no el formateado): la cantidad y el precio se usan en cálculos.
                    CellType.Numeric => DateUtil.IsCellDateFormatted(cell)
                        ? cell.DateCellValue?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                        : FormatNumber(cell.NumericCellValue),
                    CellType.Formula => cell.CachedFormulaResultType == CellType.Numeric ? FormatNumber(cell.NumericCellValue) : cell.StringCellValue,
                    _ => formatter.FormatCellValue(cell)
                };
            }
            catch (Exception)
            {
                return null; // celda con error o fórmula no evaluable: se ignora
            }
        }

        /// <summary>Quita el ruido binario del double (0.6596000000000001 → 0.6596).</summary>
        private static string FormatNumber(double value) =>
            Math.Round((decimal)value, 8).ToString(CultureInfo.InvariantCulture);
    }
}
