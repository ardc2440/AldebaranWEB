using System.ComponentModel;

namespace Aldebaran.Application.Services.Models.Reports
{
    /// <summary>
    /// Caso de uso "Exportar reporte de Referencias del Proveedor a Excel".
    /// Trae solo una de las listas, según la opción "Mostrar inventario y bodegas" del filtro.
    /// Con "Incluir compras a otros proveedores" trae en su lugar una de las listas con el detalle de las OC (Opción B).
    /// </summary>
    public sealed record ProviderReferenceReportExport(
        bool IncludeInventory,
        IReadOnlyList<ProviderReferenceReportExportRow> References,
        IReadOnlyList<ProviderReferenceReportInventoryExportRow> InventoryReferences,
        bool IncludeOtherPurchases = false,
        IReadOnlyList<ProviderReferenceReportOtherPurchaseExportRow>? OtherPurchaseReferences = null,
        IReadOnlyList<ProviderReferenceReportInventoryOtherPurchaseExportRow>? InventoryOtherPurchaseReferences = null)
    {
        public IReadOnlyList<ProviderReferenceReportOtherPurchaseExportRow> OtherPurchaseRows =>
            OtherPurchaseReferences ?? Array.Empty<ProviderReferenceReportOtherPurchaseExportRow>();
        public IReadOnlyList<ProviderReferenceReportInventoryOtherPurchaseExportRow> InventoryOtherPurchaseRows =>
            InventoryOtherPurchaseReferences ?? Array.Empty<ProviderReferenceReportInventoryOtherPurchaseExportRow>();

        public int Count => (IncludeOtherPurchases, IncludeInventory) switch
        {
            (true, true) => InventoryOtherPurchaseRows.Count,
            (true, false) => OtherPurchaseRows.Count,
            (false, true) => InventoryReferences.Count,
            _ => References.Count
        };
    }

    /// <summary>Fila de Excel sin inventario: una por proveedor-referencia. El orden de las propiedades es el orden de las columnas.</summary>
    public sealed class ProviderReferenceReportExportRow
    {
        [DisplayName("Código proveedor")]
        public string ProviderCode { get; init; } = string.Empty;
        [DisplayName("Proveedor")]
        public string ProviderName { get; init; } = string.Empty;
        [DisplayName("Línea")]
        public string LineName { get; init; } = string.Empty;
        [DisplayName("Referencia interna")]
        public string InternalReference { get; init; } = string.Empty;
        [DisplayName("Artículo")]
        public string ItemName { get; init; } = string.Empty;
        [DisplayName("Código")]
        public string ReferenceCode { get; init; } = string.Empty;
        [DisplayName("Referencia")]
        public string ReferenceName { get; init; } = string.Empty;
        [DisplayName("Referencia proveedor")]
        public string ProviderReferenceName { get; init; } = string.Empty;
    }

    /// <summary>
    /// Fila de Excel con inventario: una por proveedor-referencia, con saldos y cantidad por bodega
    /// (Bodega Local y Zona Franca, como el reporte de Inventario). El orden de las propiedades es el orden de las columnas.
    /// </summary>
    public sealed class ProviderReferenceReportInventoryExportRow
    {
        [DisplayName("Código proveedor")]
        public string ProviderCode { get; init; } = string.Empty;
        [DisplayName("Proveedor")]
        public string ProviderName { get; init; } = string.Empty;
        [DisplayName("Línea")]
        public string LineName { get; init; } = string.Empty;
        [DisplayName("Referencia interna")]
        public string InternalReference { get; init; } = string.Empty;
        [DisplayName("Artículo")]
        public string ItemName { get; init; } = string.Empty;
        [DisplayName("Código")]
        public string ReferenceCode { get; init; } = string.Empty;
        [DisplayName("Referencia")]
        public string ReferenceName { get; init; } = string.Empty;
        [DisplayName("Referencia proveedor")]
        public string ProviderReferenceName { get; init; } = string.Empty;
        [DisplayName("Comprometido")]
        public int ConfirmedAmount { get; init; }
        [DisplayName("Reservado")]
        public int ReservedAmount { get; init; }
        [DisplayName("Existente")]
        public int AvailableAmount { get; init; }
        [DisplayName("Bodega Local")]
        public int LocalWarehouse { get; init; }
        [DisplayName("Zona Franca")]
        public int FreeZone { get; init; }
    }

    /// <summary>
    /// Fila de Excel sin inventario con compras a otros proveedores (Opción B): una por cada OC a otro proveedor;
    /// la referencia sin compras a otros proveedores sale una vez, con las columnas de la OC vacías.
    /// </summary>
    public sealed class ProviderReferenceReportOtherPurchaseExportRow
    {
        [DisplayName("Código proveedor")]
        public string ProviderCode { get; init; } = string.Empty;
        [DisplayName("Proveedor")]
        public string ProviderName { get; init; } = string.Empty;
        [DisplayName("Línea")]
        public string LineName { get; init; } = string.Empty;
        [DisplayName("Referencia interna")]
        public string InternalReference { get; init; } = string.Empty;
        [DisplayName("Artículo")]
        public string ItemName { get; init; } = string.Empty;
        [DisplayName("Código")]
        public string ReferenceCode { get; init; } = string.Empty;
        [DisplayName("Referencia")]
        public string ReferenceName { get; init; } = string.Empty;
        [DisplayName("Referencia proveedor")]
        public string ProviderReferenceName { get; init; } = string.Empty;
        [DisplayName("Código proveedor OC")]
        public string OtherProviderCode { get; init; } = string.Empty;
        [DisplayName("Proveedor OC")]
        public string OtherProviderName { get; init; } = string.Empty;
        [DisplayName("Número OC")]
        public string OrderNumber { get; init; } = string.Empty;
        [DisplayName("Fecha OC")]
        public DateTime? RequestDate { get; init; }
        [DisplayName("Cantidad solicitada")]
        public int? RequestedQuantity { get; init; }
        [DisplayName("Cantidad recibida")]
        public int? ReceivedQuantity { get; init; }
        [DisplayName("Estado OC")]
        public string StatusName { get; init; } = string.Empty;
    }

    /// <summary>Fila de Excel con inventario y compras a otros proveedores (Opción B). Mismo criterio de filas que la anterior.</summary>
    public sealed class ProviderReferenceReportInventoryOtherPurchaseExportRow
    {
        [DisplayName("Código proveedor")]
        public string ProviderCode { get; init; } = string.Empty;
        [DisplayName("Proveedor")]
        public string ProviderName { get; init; } = string.Empty;
        [DisplayName("Línea")]
        public string LineName { get; init; } = string.Empty;
        [DisplayName("Referencia interna")]
        public string InternalReference { get; init; } = string.Empty;
        [DisplayName("Artículo")]
        public string ItemName { get; init; } = string.Empty;
        [DisplayName("Código")]
        public string ReferenceCode { get; init; } = string.Empty;
        [DisplayName("Referencia")]
        public string ReferenceName { get; init; } = string.Empty;
        [DisplayName("Referencia proveedor")]
        public string ProviderReferenceName { get; init; } = string.Empty;
        [DisplayName("Comprometido")]
        public int ConfirmedAmount { get; init; }
        [DisplayName("Reservado")]
        public int ReservedAmount { get; init; }
        [DisplayName("Existente")]
        public int AvailableAmount { get; init; }
        [DisplayName("Bodega Local")]
        public int LocalWarehouse { get; init; }
        [DisplayName("Zona Franca")]
        public int FreeZone { get; init; }
        [DisplayName("Código proveedor OC")]
        public string OtherProviderCode { get; init; } = string.Empty;
        [DisplayName("Proveedor OC")]
        public string OtherProviderName { get; init; } = string.Empty;
        [DisplayName("Número OC")]
        public string OrderNumber { get; init; } = string.Empty;
        [DisplayName("Fecha OC")]
        public DateTime? RequestDate { get; init; }
        [DisplayName("Cantidad solicitada")]
        public int? RequestedQuantity { get; init; }
        [DisplayName("Cantidad recibida")]
        public int? ReceivedQuantity { get; init; }
        [DisplayName("Estado OC")]
        public string StatusName { get; init; } = string.Empty;
    }
}
