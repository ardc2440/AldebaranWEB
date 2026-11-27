using System.Globalization;
using System.Text.RegularExpressions;
using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// Encabezado de la proforma: proveedor (por su nombre en el documento), número, fecha y total.
    /// Las etiquetas son las habituales de los proveedores; lo que no se encuentre lo completa el usuario en la revisión.
    /// </summary>
    public static class ProformaHeaderRules
    {
        public const int ProformaNumberMaxLength = 20;
        private const int HeaderLines = 40;

        private static readonly Regex[] NumberLabels =
        {
            new(@"(?:INVOICE\s*NO\.?|S/?C\s*No\.?|P/?I\s*No\.?|PROFORMA\s*No\.?|(?<![A-Za-z]\.?\s)\bNo\.?\s*[:：])\s*[:：|]?\s*\|?\s*([A-Z0-9][A-Z0-9/-]{4,})", RegexOptions.IgnoreCase),
            new(@"\b(SO/\d{4,})", RegexOptions.IgnoreCase)
        };

        private static readonly Regex DateValue = new(
            @"(\d{1,2}(?:st|nd|rd|th)?[ .,]+[A-Za-z]{3,9}[ .,]+\d{4}|[A-Za-z]{3,9}\.? ?\d{1,2},? ?\d{4}|\d{4}\s*[/.-]\s*\d{1,2}\s*[/.-]\s*\d{1,2}|\b4\d{4}(?:\.0+)?\b)",
            RegexOptions.IgnoreCase);

        private static readonly string[] DateFormats = { "MMM d yyyy", "MMMM d yyyy", "d MMM yyyy", "d MMMM yyyy", "yyyy/M/d", "yyyy-M-d", "yyyy.M.d" };

        /// <summary>Palabras de los nombres de proveedor que no los distinguen.</summary>
        private static readonly HashSet<string> GenericWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "LTD", "CO", "IMP", "EXP", "AND", "LIMITED", "CORP", "INTERNATIONAL", "INTL", "TRADING", "TRADE", "IMPORT", "EXPORT", "GROUP", "LTDA", "INDUSTRY", "THE", "COMPANY", "CORPORATION", "SAS"
        };

        public static string? FindProformaNumber(IReadOnlyList<string> lines)
        {
            foreach (var label in NumberLabels)
                foreach (var line in lines.Take(HeaderLines))
                {
                    var match = label.Match(line);
                    if (match.Success)
                        return Truncate(match.Groups[1].Value.Trim(), ProformaNumberMaxLength);
                }
            return null;
        }

        /// <summary>Fecha junto a la etiqueta DATE (en la misma línea o en la siguiente).</summary>
        public static DateTime? FindProformaDate(IReadOnlyList<string> lines)
        {
            for (var i = 0; i < Math.Min(lines.Count, HeaderLines); i++)
            {
                if (!Regex.IsMatch(lines[i], @"\bDATE\b", RegexOptions.IgnoreCase))
                    continue;
                foreach (var candidate in new[] { lines[i], i + 1 < lines.Count ? lines[i + 1] : string.Empty })
                {
                    var match = DateValue.Match(candidate);
                    var date = match.Success ? ParseDate(match.Groups[1].Value) : null;
                    if (date.HasValue)
                        return date;
                }
            }
            return null;
        }

        public static DateTime? ParseDate(string text)
        {
            var value = text.Trim();
            // Fecha de Excel guardada como número de serie (46337 = 2026-11-11).
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var serial))
                return serial is > 30000 and < 60000 ? DateTime.FromOADate(Math.Floor(serial)) : null;
            var clean = Regex.Replace(value, @"(\d)(st|nd|rd|th)\b", "$1", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"[.,]", " ");
            clean = Regex.Replace(clean, @"\s*([/-])\s*", "$1");
            clean = Regex.Replace(clean, @"\s+", " ").Trim();
            clean = Regex.Replace(clean, @"^([A-Za-z]+)(\d)", "$1 $2");
            return DateTime.TryParseExact(clean, DateFormats, CultureInfo.GetCultureInfo("en-US"), DateTimeStyles.AllowWhiteSpaces, out var date) ? date : null;
        }

        /// <summary>
        /// Proveedor cuyo nombre aparece en el documento. Las palabras poco frecuentes entre proveedores pesan más
        /// (BND identifica; NINGBO no). Si la coincidencia no es suficiente, no se adivina.
        /// </summary>
        public static int? DetectProvider(IReadOnlyList<string> lines, IReadOnlyList<ProformaProvider> providers)
        {
            var text = " " + Words(string.Join(" ", lines)) + " ";
            var tokens = providers.ToDictionary(p => p.ProviderId, p => Words(p.ProviderName).Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(t => t.Length > 2 && !GenericWords.Contains(t)).Distinct().ToList());
            var frequency = tokens.SelectMany(t => t.Value).GroupBy(t => t).ToDictionary(g => g.Key, g => g.Count());
            int? best = null;
            var bestScore = 0d;
            foreach (var (providerId, words) in tokens)
            {
                if (words.Count == 0)
                    continue;
                var matched = words.Where(w => text.Contains($" {w} ")).ToList();
                var score = matched.Sum(w => 1d / frequency[w]) / words.Sum(w => 1d / frequency[w]) + matched.Count * 0.01;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = providerId;
                }
            }
            return bestScore >= 0.5 ? best : null;
        }

        /// <summary>
        /// Total de la proforma: en la última fila que contiene TOTAL (sin subtotales ni el total en letras), el mayor
        /// número escrito con decimales (los valores llevan decimales; las cantidades no).
        /// </summary>
        public static decimal? FindProformaTotal(IReadOnlyList<IReadOnlyList<string>> rows)
        {
            for (var i = rows.Count - 1; i >= 0; i--)
            {
                var text = string.Join(" | ", rows[i]);
                if (!Regex.IsMatch(text, @"(?<!SUB)TOTAL", RegexOptions.IgnoreCase) || Regex.IsMatch(text, @"\bSAY\b", RegexOptions.IgnoreCase))
                    continue;
                var amounts = ProformaLineRules.ReadNumbers(text).Where(n => n.HasDecimals).Select(n => n.Value).ToList();
                if (amounts.Count > 0)
                    return amounts.Max();
            }
            return null;
        }

        private static string Words(string text) => Regex.Replace(text.ToUpperInvariant(), @"[^A-Z0-9 ]", " ");

        private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];
    }
}
