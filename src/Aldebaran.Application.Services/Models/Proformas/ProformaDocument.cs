namespace Aldebaran.Application.Services.Models.Proformas
{
    /// <summary>
    /// Contenido de una proforma independiente de su formato: líneas de texto del documento (para el encabezado)
    /// y filas de celdas (para las líneas de producto). Lo produce un lector y lo consume el intérprete.
    /// </summary>
    public sealed class ProformaDocument
    {
        public ProformaDocument(string source, IReadOnlyList<string> textLines, IReadOnlyList<IReadOnlyList<string>> rows, string? warning = null)
        {
            Source = source;
            TextLines = textLines;
            Rows = rows;
            Warning = warning;
        }

        /// <summary>Forma en que se leyó (Excel, Word, PDF, Imagen con OCR).</summary>
        public string Source { get; }

        /// <summary>Texto del documento por líneas, en orden de lectura.</summary>
        public IReadOnlyList<string> TextLines { get; }

        /// <summary>Filas con sus celdas no vacías, en orden de lectura.</summary>
        public IReadOnlyList<IReadOnlyList<string>> Rows { get; }

        /// <summary>Aviso de la lectura (por ejemplo, PDF sin texto) o null.</summary>
        public string? Warning { get; }
    }
}
