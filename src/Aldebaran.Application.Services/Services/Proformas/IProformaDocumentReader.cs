using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Lee el archivo de una proforma (PDF, Excel, Word o imagen) y lo lleva al modelo común ProformaDocument.</summary>
    public interface IProformaDocumentReader
    {
        ProformaDocument Read(Stream content, string fileName);
    }
}
