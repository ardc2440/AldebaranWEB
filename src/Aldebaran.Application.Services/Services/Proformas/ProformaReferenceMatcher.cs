using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// Busca, entre las referencias de un artículo, las que nombra el texto de la línea (color, material o variante):
    /// por el nombre de la referencia o por un término del diccionario de la proforma. Tolera un error de escritura
    /// en palabras de 5 letras o más (sliver → silver).
    /// </summary>
    public static class ProformaReferenceMatcher
    {
        private const int MinLengthForTypo = 5;

        public static IReadOnlyList<ProformaCatalogReference> Match(string referenceText, IReadOnlyList<ProformaCatalogReference> references, IReadOnlyDictionary<string, IReadOnlyList<string>> dictionary)
        {
            var words = Words(referenceText);
            if (words.Count == 0 || references.Count == 0)
                return Array.Empty<ProformaCatalogReference>();

            // Frases encontradas: términos del diccionario y nombres de las referencias, con la posición que ocupan.
            var found = new List<(int Start, int Length, IReadOnlyList<string> Names)>();
            foreach (var (term, targets) in dictionary)
                foreach (var start in Positions(words, Words(term)))
                    found.Add((start, Words(term).Count, targets));
            foreach (var reference in references)
                foreach (var start in Positions(words, Words(reference.ReferenceName)))
                    found.Add((start, Words(reference.ReferenceName).Count, new[] { reference.ReferenceName }));

            // Si una frase más larga contiene a otra ("light gray" ⊃ "gray"), vale la larga.
            var names = found.Where(f => !found.Any(o => o.Length > f.Length && o.Start <= f.Start && f.Start + f.Length <= o.Start + o.Length))
                             .SelectMany(f => f.Names)
                             .Select(ProformaTextRules.Normalize)
                             .ToHashSet(StringComparer.Ordinal);
            return references.Where(r => names.Contains(ProformaTextRules.Normalize(r.ReferenceName))).ToList();
        }

        private static List<string> Words(string? text) =>
            ProformaTextRules.Normalize(text).Split(new[] { ' ', '|', '(', ')', ',', '/', '-', '.', ':', ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();

        /// <summary>Posiciones donde la frase aparece completa, palabra por palabra y en orden.</summary>
        private static IEnumerable<int> Positions(IReadOnlyList<string> words, IReadOnlyList<string> phrase)
        {
            if (phrase.Count == 0 || phrase.Count > words.Count)
                yield break;
            for (var i = 0; i + phrase.Count <= words.Count; i++)
                if (phrase.Select((p, k) => SameWord(words[i + k], p)).All(x => x))
                    yield return i;
        }

        private static bool SameWord(string word, string expected) =>
            word == expected || (expected.Length >= MinLengthForTypo && word.Length >= MinLengthForTypo
                                 && (ProformaTextRules.Levenshtein(word, expected) <= 1 || IsAdjacentSwap(word, expected)));

        /// <summary>Dos letras vecinas intercambiadas (sliver ↔ silver).</summary>
        private static bool IsAdjacentSwap(string a, string b)
        {
            if (a.Length != b.Length)
                return false;
            var diff = Enumerable.Range(0, a.Length).Where(i => a[i] != b[i]).ToList();
            return diff.Count == 2 && diff[1] == diff[0] + 1 && a[diff[0]] == b[diff[1]] && a[diff[1]] == b[diff[0]];
        }
    }
}
