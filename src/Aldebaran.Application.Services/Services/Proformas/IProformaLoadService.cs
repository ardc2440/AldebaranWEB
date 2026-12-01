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
        /// <remarks>
        /// providerId y proformaNumber los ingresa el usuario antes de cargar y priman sobre lo leído: con ellos se busca
        /// la OC existente. Si lo leído no coincide se agrega una alerta al encabezado (no bloquea).
        /// </remarks>
        Task<ProformaLoadResult> LoadAsync(Stream content, string originalFileName, int employeeId, int providerId, string proformaNumber, CancellationToken ct = default);

        /// <summary>Proveedores para seleccionar antes de cargar.</summary>
        Task<IReadOnlyList<ProformaProvider>> GetProvidersAsync(CancellationToken ct = default);
    }
}
