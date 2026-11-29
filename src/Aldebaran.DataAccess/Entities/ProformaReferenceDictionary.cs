using Aldebaran.DataAccess.Core;

namespace Aldebaran.DataAccess.Entities
{
    /// <summary>Equivalencia de un término de proforma con un nombre de referencia de Aldebaran (dbo.PROFORMA_REFERENCE_DICTIONARY).</summary>
    public class ProformaReferenceDictionary : ITrackeable
    {
        public int ProformaReferenceDictionaryId { get; set; }
        public string SourceTerm { get; set; } = null!;
        public string ReferenceName { get; set; } = null!;
        public bool IsActive { get; set; }
        public DateTime CreationDate { get; set; }
    }
}
