#nullable enable
using Aldebaran.Application.Services.Proformas;
using Aldebaran.Web.Models;
using Microsoft.Extensions.Options;

namespace Aldebaran.Web.Services.Proformas
{
    /// <summary>
    /// Guarda los archivos de proforma en la subcarpeta "Proformas" de AppSettings:ImageRepositoryPath.
    /// A diferencia de las imágenes, la subcarpeta NO se publica en /externalimages (ver Program.cs): los archivos solo
    /// se descargan por ProformaFilesController, con autorización por rol.
    /// </summary>
    public sealed class ProformaFileStorage : IProformaFileStorage
    {
        public const string FolderName = "Proformas";
        private readonly string _folder;

        public ProformaFileStorage(IOptions<AppSettings> settings)
        {
            var root = settings?.Value?.ImageRepositoryPath ?? throw new ArgumentNullException(nameof(settings));
            _folder = Path.Combine(Directory.GetCurrentDirectory(), root, FolderName);
        }

        public async Task<string> SaveAsync(Stream content, string originalFileName, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(content);
            await using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, ct);
            var bytes = buffer.ToArray();
            var error = Validate(originalFileName, bytes);
            if (error != null)
                throw new ArgumentException(error);

            Directory.CreateDirectory(_folder);
            var fileName = ProformaFileRules.BuildStoredFileName(originalFileName, DateTime.Now);
            await File.WriteAllBytesAsync(Path.Combine(_folder, fileName), bytes, ct);
            return fileName;
        }

        private static string? Validate(string originalFileName, byte[] bytes) =>
            ProformaFileRules.Validate(originalFileName, bytes.LongLength, bytes.AsSpan(0, Math.Min(bytes.Length, ProformaFileRules.SignatureLength)));

        public Stream? OpenRead(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return null;
            // Solo el nombre: nunca rutas recibidas desde fuera.
            var path = Path.Combine(_folder, Path.GetFileName(fileName));
            return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
        }
    }
}
