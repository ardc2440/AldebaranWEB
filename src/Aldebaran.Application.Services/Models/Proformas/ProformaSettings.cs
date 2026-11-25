namespace Aldebaran.Application.Services.Models.Proformas
{
    /// <summary>Parámetros de la carga de proformas.</summary>
    public class ProformaSettings
    {
        /// <summary>Bodega que se asigna por defecto a las líneas de la orden de compra temporal.</summary>
        public short DefaultWarehouseId { get; set; }
    }
}
