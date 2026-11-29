using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Reglas de texto compartidas por la interpretación y la validación de proformas.</summary>
    public static class ProformaTextRules
    {
        /// <summary>Código de artículo de PROMOS: 2-3 letras, guion y número o palabra (VA-984, MU-211-1, ML-TOYOTA, VA-984-SURA).</summary>
        public static readonly Regex ItemCode = new(@"(?<![A-Z0-9])([A-Z]{2,3}-(?:\d+[A-Z]?|[A-Z]{3,})(?:-[A-Z0-9]+)*)(?![A-Z0-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>Minúsculas, sin tildes y con espacios simples (para comparar términos).</summary>
        public static string Normalize(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;
            var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (var c in decomposed)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            return Regex.Replace(sb.ToString().Normalize(NormalizationForm.FormC), @"\s+", " ");
        }

        /// <summary>Distancia de edición entre dos palabras (para tolerar errores de escritura: sliver → silver).</summary>
        public static int Levenshtein(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (var j = 0; j <= b.Length; j++) d[0, j] = j;
            for (var i = 1; i <= a.Length; i++)
                for (var j = 1; j <= b.Length; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return d[a.Length, b.Length];
        }
    }
}
