namespace Aldebaran.Application.Services.Models.Proformas
{
    /// <summary>Equivalencia del diccionario: término de la proforma → nombre de referencia de Aldebaran.</summary>
    public sealed class ProformaDictionaryEntry
    {
        public int Id { get; set; }
        public string SourceTerm { get; set; } = string.Empty;
        public string ReferenceName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime? CreationDate { get; set; }
    }
}
