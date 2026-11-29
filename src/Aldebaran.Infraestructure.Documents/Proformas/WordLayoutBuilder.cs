using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Infraestructure.Documents.Proformas
{
    /// <summary>
    /// Reconstruye filas y celdas a partir de palabras con posición: agrupa por línea (misma altura, con tolerancia)
    /// y separa celdas cuando el espacio horizontal entre palabras supera un umbral.
    /// </summary>
    public static class WordLayoutBuilder
    {
        public static ProformaDocument Build(string source, IEnumerable<PositionedWord> words, double lineTolerance, double cellGap, string? warning = null)
        {
            var rows = new List<IReadOnlyList<string>>();
            foreach (var page in words.GroupBy(w => w.Page).OrderBy(g => g.Key))
                foreach (var line in GroupLines(page, lineTolerance))
                    rows.Add(SplitCells(line, cellGap));
            return new ProformaDocument(source, rows.Select(r => string.Join(" | ", r)).ToList(), rows, warning);
        }

        private static IEnumerable<List<PositionedWord>> GroupLines(IEnumerable<PositionedWord> words, double tolerance)
        {
            var lines = new List<List<PositionedWord>>();
            foreach (var word in words.OrderBy(w => w.Y).ThenBy(w => w.X))
            {
                var current = lines.LastOrDefault();
                if (current != null && Math.Abs(current.Average(w => w.Y) - word.Y) <= tolerance)
                    current.Add(word);
                else
                    lines.Add(new List<PositionedWord> { word });
            }
            return lines;
        }

        private static IReadOnlyList<string> SplitCells(IEnumerable<PositionedWord> line, double cellGap)
        {
            var cells = new List<string>();
            var current = new List<string>();
            var lastRight = double.MinValue;
            foreach (var word in line.OrderBy(w => w.X))
            {
                if (current.Count > 0 && word.X - lastRight > cellGap)
                {
                    cells.Add(string.Join(" ", current));
                    current.Clear();
                }
                current.Add(word.Text);
                lastRight = word.X + word.Width;
            }
            if (current.Count > 0)
                cells.Add(string.Join(" ", current));
            return cells;
        }
    }
}
