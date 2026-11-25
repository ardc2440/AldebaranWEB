namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// Almacenamiento de los archivos de proforma (implementado en la capa web sobre la carpeta configurada).
    /// Solo maneja archivos; el nombre guardado lo registra la orden de compra temporal.
    /// </summary>
    public interface IProformaFileStorage
    {
        /// <summary>Valida y guarda el archivo; devuelve el nombre asignado. Lanza ArgumentException si no es válido.</summary>
        Task<string> SaveAsync(Stream content, string originalFileName, CancellationToken ct = default);

        /// <summary>Abre el archivo para lectura o devuelve null si no existe.</summary>
        Stream? OpenRead(string? fileName);
    }
}
