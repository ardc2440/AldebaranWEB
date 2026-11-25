using Aldebaran.DataAccess.Core;

namespace Aldebaran.DataAccess.Entities
{
    /// <summary>Parámetro del sistema llave-valor (dbo.SYSTEM_PARAMETERS).</summary>
    public class SystemParameter : ITrackeable
    {
        public string ParameterKey { get; set; } = null!;
        public string? ParameterValue { get; set; }
        public string? Description { get; set; }
        public DateTime UpdateDate { get; set; }
    }
}
