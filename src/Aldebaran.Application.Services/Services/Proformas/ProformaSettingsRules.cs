using System.Globalization;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Reglas puras de los parámetros de proformas (llaves de SYSTEM_PARAMETERS y conversión de valores).</summary>
    public static class ProformaSettingsRules
    {
        public const string DefaultWarehouseKey = "PROFORMA_DEFAULT_WAREHOUSE_ID";

        /// <summary>Convierte el valor guardado en una bodega; null si está vacío o no es válido.</summary>
        public static short? ParseWarehouseId(string? value) =>
            short.TryParse(value?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;

        public static string FormatWarehouseId(short warehouseId) => warehouseId.ToString(CultureInfo.InvariantCulture);
    }
}
