using Aldebaran.DataAccess.Core;

namespace Aldebaran.DataAccess.Entities
{
    /// <summary>Funcionario que ocultó (revisó) la alerta en el Tablero.</summary>
    public class VisualizedTransitOrderAlert : ITrackeable
    {
        public int TransitOrderAlertId { get; set; }
        public int EmployeeId { get; set; }
        public DateTime VisualizedDate { get; set; } = DateTime.Now;

        public TransitOrderAlert TransitOrderAlert { get; set; } = null!;
        public Employee Employee { get; set; } = null!;
    }
}
