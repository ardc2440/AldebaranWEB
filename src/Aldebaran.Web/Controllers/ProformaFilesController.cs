#nullable enable
using Aldebaran.Application.Services.Proformas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;

namespace Aldebaran.Web.Controllers
{
    /// <summary>
    /// Entrega el archivo de una proforma a los usuarios autorizados. PDF e imágenes se muestran en el navegador
    /// (revisión lado a lado); Excel y Word se descargan.
    /// </summary>
    [Authorize(Roles = "Administrador,Cargar proformas,Aprobar órdenes de compra temporales")]
    [Route("proforma-files")]
    public class ProformaFilesController : Controller
    {
        private static readonly FileExtensionContentTypeProvider ContentTypes = new();
        private readonly IProformaFileStorage _storage;

        public ProformaFilesController(IProformaFileStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        [HttpGet("{fileName}")]
        public IActionResult Get(string fileName, [FromQuery] string? name = null)
        {
            if (!ProformaFileRules.IsAllowedExtension(fileName))
                return NotFound();
            var stream = _storage.OpenRead(fileName);
            if (stream == null)
                return NotFound();

            var contentType = ContentTypes.TryGetContentType(fileName, out var type) ? type : "application/octet-stream";
            var inline = contentType is "application/pdf" or "image/jpeg";
            var downloadName = string.IsNullOrWhiteSpace(name) ? Path.GetFileName(fileName) : Path.GetFileName(name);
            return inline ? File(stream, contentType) : File(stream, contentType, downloadName);
        }
    }
}
