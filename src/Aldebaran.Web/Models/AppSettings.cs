namespace Aldebaran.Web.Models
{
    public class AppSettings
    {
        public int[] RefreshIntervalOptionsMinutes { get; set; }
        public TimeSpan SlidingExpirationCache { get; set; }
        public int DefaultIntervalOption { get; set; }
        public int PurchaseOrderWhiteFlag { get; set; }
        public int PurchaseOrderYellowFlag { get; set; }
        public int PurchaseOrderRedFlag { get; set; }
        public bool TrackEnabled { get; set; }
        public int VariationMonthNumber { get; set; }
        public string ImageRepositoryPath { get; set; }
        public int ProcessSatelliteId { get; set; }
        public bool RequirePurchaseOrderAdjustmentApproval { get; set; }
        /// <summary>
        /// Al modificar una OC sin proforma asociada: true exige costo unitario mayor a cero (comportamiento anterior);
        /// false permite guardar con costo 0 (OC en tránsito sin precio). No aplica a OC de proforma ni a crear o confirmar.
        /// </summary>
        public bool RequireUnitCostOnManualPurchaseOrderUpdate { get; set; } = true;
        /// <summary>Fecha de corte: el costo 0 solo se admite en OC creadas antes de esta fecha (las anteriores en tránsito sin precio).</summary>
        public DateTime? ZeroUnitCostAllowedBeforeDate { get; set; }
    }
}