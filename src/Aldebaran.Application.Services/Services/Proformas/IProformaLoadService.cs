using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Carga de una proforma: lee el archivo, lo interpreta, lo valida y crea la OC temporal.</summary>
    public interface IProformaLoadService
    {
        /// <summary>
        /// Lanza ArgumentException si el archivo no es válido o no se puede leer. Si la proforma (proveedor + número)
        /// ya fue cargada no crea otra OC temporal ni guarda el archivo: devuelve el resultado con IsDuplicate.
        /// </summary>
        Task<ProformaLoadResult> LoadAsync(Stream content, string originalFileName, int employeeId, CancellationToken ct = default);
    }
}
