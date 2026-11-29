using System.Globalization;
using System.Text.RegularExpressions;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// Reglas para reconocer las líneas de producto de una proforma sin depender de los nombres de las columnas:
    /// una fila es línea de producto cuando tiene tres números con cantidad × precio = valor.
    /// </summary>
    public static class ProformaLineRules
    {
        public readonly record struct NumberToken(decimal Value, bool HasDecimals, int Position);
        public readonly record struct QuantityPrice(decimal Quantity, decimal UnitCost, decimal Amount, bool AmountCalculated = false);

        private static readonly Regex Currency = new(@"(?i)(?:usd|us)?\$|\busd", RegexOptions.Compiled);
        private static readonly Regex Number = new(@"(?<![A-Za-z0-9-])(\d{1,3}(?:,\d{3})+|\d+)(\.\d+)?\s*(k)?(?![\d])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex MultiReference = new(@"([A-Za-z]+(?: [A-Za-z]+)?)\s+(\d+(?:\.\d+)?)\s*k\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>Números del texto, quitando monedas y códigos de artículo. "2k" = 2.000.</summary>
        public static IReadOnlyList<NumberToken> ReadNumbers(string text)
        {
            var clean = Currency.Replace(ProformaTextRules.ItemCode.Replace(text, " "), " ");
            return Number.Matches(clean).Select(m =>
            {
                var value = decimal.Parse(m.Groups[1].Value.Replace(",", string.Empty) + m.Groups[2].Value, CultureInfo.InvariantCulture);
                return new NumberToken(m.Groups[3].Success ? value * 1000 : value, m.Groups[2].Success, m.Index);
            }).ToList();
        }

        /// <summary>
        /// Busca cantidad, precio y valor (cantidad × precio ≈ valor, o precio y valor en cero para bonificaciones).
        /// Prefiere precios con decimales y las cifras más a la derecha de la fila (allí van cantidad, precio y valor).
        /// </summary>
        public static QuantityPrice? FindQuantityPrice(string text)
        {
            var numbers = ReadNumbers(text);
            QuantityPrice? best = null;
            int bestScore = int.MinValue, bestK = -1;
            for (var i = 0; i < numbers.Count; i++)
                for (var j = i + 1; j < numbers.Count; j++)
                    for (var k = j + 1; k < numbers.Count; k++)
                    {
                        var (q, p, a) = (numbers[i].Value, numbers[j].Value, numbers[k].Value);
                        if (q < 1 || q != Math.Floor(q) || p >= q || !Matches(q, p, a))
                            continue;
                        var score = (p != Math.Floor(p) ? 4 : 0) + (p == 0 ? 2 : 0) + (q >= 50 ? 1 : 0);
                        if (score > bestScore || (score == bestScore && k >= bestK))
                        {
                            bestScore = score;
                            bestK = k;
                            best = new QuantityPrice(q, p, a);
                        }
                    }
            return best ?? (ProformaTextRules.ItemCode.IsMatch(text) ? FindQuantityPriceWithoutAmount(numbers) : null);
        }

        /// <summary>
        /// Respaldo cuando el valor no se leyó (p. ej. OCR que pierde la última celda), solo en filas con código PROMOS:
        /// la fila tiene exactamente
        /// una cantidad entera y a su derecha un precio con decimales menor que ella. El valor se calcula.
        /// </summary>
        private static QuantityPrice? FindQuantityPriceWithoutAmount(IReadOnlyList<NumberToken> numbers)
        {
            if (numbers.Count != 2)
                return null;
            var (q, p) = (numbers[0], numbers[1]);
            if (q.HasDecimals || q.Value < 1 || !p.HasDecimals || p.Value <= 0 || p.Value >= q.Value)
                return null;
            return new QuantityPrice(q.Value, p.Value, q.Value * p.Value, AmountCalculated: true);
        }

        private static bool Matches(decimal quantity, decimal price, decimal amount) =>
            (price == 0 && amount == 0) || (amount > 0 && Math.Abs(quantity * price - amount) <= Math.Max(0.02m, amount * 0.005m));

        /// <summary>
        /// Varias referencias con su cantidad en una misma celda ("GREEN 2k GREY 2K"): devuelve cada término con su
        /// cantidad solo si todos los términos son referencias conocidas y la suma coincide con la cantidad de la fila.
        /// </summary>
        public static IReadOnlyList<(string Term, decimal Quantity)> SplitMultiReference(string text, decimal rowQuantity, Func<string, bool> isKnownTerm)
        {
            var parts = MultiReference.Matches(text)
                .Select(m => (Term: m.Groups[1].Value.Trim(), Quantity: decimal.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) * 1000))
                .ToList();
            if (parts.Count < 2 || !parts.All(p => isKnownTerm(p.Term)) || parts.Sum(p => p.Quantity) != rowQuantity)
                return Array.Empty<(string, decimal)>();
            return parts;
        }
    }
}
