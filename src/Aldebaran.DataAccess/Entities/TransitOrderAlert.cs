using Aldebaran.DataAccess.Core;

namespace Aldebaran.DataAccess.Entities
{
    /// <summary>Alerta: pedido anulado (cancelado, cerrado o disminuido) cuyas referencias tienen OC en tránsito.</summary>
    public class TransitOrderAlert : ITrackeable
    {
        public int TransitOrderAlertId { get; set; }
        public int CustomerOrderId { get; set; }
        /// <summary>C = cancelación, X = cierre con pendiente, D = disminución de cantidades.</summary>
        public string AnnulmentType { get; set; } = null!;
        public DateTime AlertDate { get; set; } = DateTime.Now;
        public int? EmployeeId { get; set; }
        public DateTime? EmailSentDate { get; set; }

        public CustomerOrder CustomerOrder { get; set; } = null!;
        public Employee? Employee { get; set; }
        public ICollection<TransitOrderAlertDetail> Details { get; set; } = new List<TransitOrderAlertDetail>();
        public ICollection<VisualizedTransitOrderAlert> Visualizations { get; set; } = new List<VisualizedTransitOrderAlert>();
    }
}
