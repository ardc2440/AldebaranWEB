namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// Vista previa en HTML de las proformas que el navegador no muestra (Word y Excel): párrafos, tablas con celdas
    /// combinadas e imágenes incrustadas. Todo el texto se codifica; no se ejecuta nada que venga en el archivo.
    /// </summary>
    public interface IProformaDocumentPreviewer
    {
        /// <summary>El formato tiene vista previa en HTML (.docx, .xls, .xlsx). PDF e imágenes los muestra el navegador.</summary>
        bool CanPreview(string fileName);

        /// <summary>HTML de la vista previa, o null si el formato no tiene vista previa.</summary>
        string? ToHtml(Stream content, string fileName);
    }
}
