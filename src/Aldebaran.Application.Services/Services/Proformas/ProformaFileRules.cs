namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>
    /// Reglas puras de los archivos de proforma: formatos admitidos, tamaño máximo, firma del contenido
    /// (el archivo debe ser realmente del tipo que indica su extensión) y nombre con el que se guarda.
    /// </summary>
    public static class ProformaFileRules
    {
        public const long MaxBytes = 20 * 1024 * 1024;

        private static readonly byte[] Pdf = { 0x25, 0x50, 0x44, 0x46 };              // %PDF
        private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF };
        private static readonly byte[] Zip = { 0x50, 0x4B, 0x03, 0x04 };              // .xlsx y .docx (Office Open XML)
        private static readonly byte[] Ole = { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }; // .xls (Office 97-2003)

        private static readonly Dictionary<string, byte[]> Signatures = new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = Pdf, [".jpg"] = Jpeg, [".jpeg"] = Jpeg, [".xlsx"] = Zip, [".docx"] = Zip, [".xls"] = Ole
        };

        /// <summary>Extensiones admitidas, para el selector de archivos.</summary>
        public static string AcceptedExtensions => string.Join(",", Signatures.Keys);

        public static int SignatureLength => Signatures.Values.Max(s => s.Length);

        public static bool IsAllowedExtension(string? fileName) =>
            !string.IsNullOrWhiteSpace(fileName) && Signatures.ContainsKey(Path.GetExtension(fileName));

        public static bool IsAllowedSize(long length) => length > 0 && length <= MaxBytes;

        /// <summary>El inicio del contenido corresponde a la extensión del archivo.</summary>
        public static bool HasValidSignature(string fileName, ReadOnlySpan<byte> header) =>
            Signatures.TryGetValue(Path.GetExtension(fileName), out var signature) && header.StartsWith(signature);

        /// <summary>Nombre con el que se guarda: no depende del nombre original (que puede traer caracteres o rutas no válidas).</summary>
        public static string BuildStoredFileName(string originalFileName, DateTime now) =>
            $"P{now:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}{Path.GetExtension(originalFileName).ToLowerInvariant()}";

        /// <summary>Valida un archivo antes de guardarlo; devuelve el motivo del rechazo o null si es válido.</summary>
        public static string? Validate(string? fileName, long length, ReadOnlySpan<byte> header)
        {
            if (!IsAllowedExtension(fileName))
                return "Formato no admitido. Use PDF, Excel (.xls o .xlsx), Word (.docx) o imagen JPG.";
            if (!IsAllowedSize(length))
                return $"El archivo debe tener contenido y pesar máximo {MaxBytes / 1024 / 1024} MB.";
            if (!HasValidSignature(fileName!, header))
                return "El contenido del archivo no corresponde a su extensión.";
            return null;
        }
    }
}
