using System.Text.RegularExpressions;
using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// El usuario indica proveedor y número de proforma antes de cargar el archivo. Esos datos priman: con ellos se
    /// busca la OC (manual o de una carga anterior) y quedan en el encabezado. Lo leído del documento solo se compara:
    /// si no coincide se avisa, sin bloquear (p. ej. el proveedor solo aparece en el logo, que es imagen).
    /// </summary>
    public static class ProformaEnteredHeaderRules
    {
        public const int MaxNumberLength = 20;

        /// <summary>Error de lo ingresado antes de cargar, o null si está completo.</summary>
        public static string? Validate(int? providerId, string? proformaNumber)
        {
            if (providerId == null)
                return "Seleccione el proveedor de la proforma.";
            var number = (proformaNumber ?? string.Empty).Trim();
            if (number.Length == 0)
                return "Ingrese el número de la proforma.";
            if (number.Length > MaxNumberLength)
                return $"El número de la proforma admite máximo {MaxNumberLength} caracteres.";
            return null;
        }

        /// <summary>Mismo número sin tener en cuenta mayúsculas, espacios, barras, guiones ni puntos (SO/011533 = so 011533).</summary>
        public static bool SameNumber(string? a, string? b) =>
            Normalize(a).Length > 0 && Normalize(a) == Normalize(b);

        private static string Normalize(string? value) =>
            Regex.Replace(value ?? string.Empty, @"[\s/\\\-_.#]", string.Empty).ToUpperInvariant();

        /// <summary>
        /// Aplica lo ingresado a la lectura (conserva lo leído en ReadProviderId / ReadProformaNumber) y devuelve las
        /// alertas de diferencia entre lo ingresado y lo leído.
        /// </summary>
        public static IReadOnlyList<string> Apply(ProformaReading reading, int providerId, string proformaNumber, Func<int?, string?> providerName)
        {
            ArgumentNullException.ThrowIfNull(reading);
            var number = proformaNumber.Trim();
            reading.ReadProviderId = reading.ProviderId;
            reading.ReadProformaNumber = reading.ProformaNumber;
            reading.HasEnteredHeader = true;
            var alerts = new List<string>();
            if (reading.ReadProviderId == null)
                alerts.Add($"No se pudo leer el proveedor en el documento: se usa el seleccionado ({providerName(providerId)}). Verifíquelo contra el documento.");
            else if (reading.ReadProviderId != providerId)
                alerts.Add($"El proveedor seleccionado ({providerName(providerId)}) no coincide con el leído en el documento ({providerName(reading.ReadProviderId)}): se usa el seleccionado. Verifíquelo contra el documento.");
            if (string.IsNullOrWhiteSpace(reading.ReadProformaNumber))
                alerts.Add($"No se pudo leer el número de la proforma en el documento: se usa el ingresado ({number}). Verifíquelo contra el documento.");
            else if (!SameNumber(number, reading.ReadProformaNumber))
                alerts.Add($"El número de proforma ingresado ({number}) no coincide con el leído en el documento ({reading.ReadProformaNumber}): se usa el ingresado. Verifíquelo contra el documento.");
            reading.ProviderId = providerId;
            reading.ProformaNumber = number;
            return alerts;
        }
    }
}
