using Aldebaran.Application.Services.Models.Reports;
using Entities = Aldebaran.DataAccess.Entities.Reports;

namespace Aldebaran.Application.Services.Reports
{
    /// <summary>
    /// Convierte las filas del SP (una por proveedor, referencia y bodega) en filas de Excel:
    /// una por proveedor-referencia, con o sin inventario según la opción del filtro. Con compras a otros proveedores
    /// (Opción B) sale una fila por cada OC a otro proveedor, conservando las columnas actuales.
    /// </summary>
    internal static class ProviderReferenceReportExportRowBuilder
    {
        /// <summary>Códigos de bodega (warehouses.WAREHOUSE_ID = WAREHOUSE_CODE): 1 Bodega Local, 2 Zona Franca.</summary>
        internal const short LocalWarehouseId = 1;
        internal const short FreeZoneWarehouseId = 2;

        public static ProviderReferenceReportExport Build(IEnumerable<Entities.ProviderReferenceReport>? rows, bool includeInventory,
            IEnumerable<Entities.ProviderReferenceOtherPurchase>? otherPurchases = null)
        {
            var groups = (rows ?? Enumerable.Empty<Entities.ProviderReferenceReport>())
                         .GroupBy(r => (r.ProviderId, r.ReferenceId))
                         .Select(g => (Row: g.First(), Rows: g))
                         .OrderBy(g => g.Row.ProviderName).ThenBy(g => g.Row.LineName).ThenBy(g => g.Row.ItemName).ThenBy(g => g.Row.ReferenceName)
                         .ToList();

            var purchases = ProviderReferenceReportTreeBuilder.OtherPurchasesLookup(otherPurchases);
            if (purchases != null)
                return BuildWithOtherPurchases(groups.Select(g => (g.Row, (IEnumerable<Entities.ProviderReferenceReport>)g.Rows)).ToList(), includeInventory, purchases);

            return includeInventory
                ? new ProviderReferenceReportExport(true, Array.Empty<ProviderReferenceReportExportRow>(), groups.Select(g => ToInventoryRow(g.Row, g.Rows)).ToList())
                : new ProviderReferenceReportExport(false, groups.Select(g => ToRow(g.Row)).ToList(), Array.Empty<ProviderReferenceReportInventoryExportRow>());
        }

        private static ProviderReferenceReportExport BuildWithOtherPurchases(IReadOnlyList<(Entities.ProviderReferenceReport Row, IEnumerable<Entities.ProviderReferenceReport> Rows)> groups,
            bool includeInventory, ILookup<(int, int), ProviderReferenceOtherPurchase> purchases)
        {
            // Una fila por OC a otro proveedor; sin compras, una fila con las columnas de la OC vacías (null = celda vacía).
            IEnumerable<ProviderReferenceOtherPurchase?> PurchasesOf(Entities.ProviderReferenceReport row)
            {
                var list = purchases[(row.ProviderId, row.ReferenceId)].ToList();
                return list.Count > 0 ? list : new ProviderReferenceOtherPurchase?[] { null };
            }

            if (includeInventory)
            {
                var inventoryRows = groups.SelectMany(g => PurchasesOf(g.Row).Select(p => ToInventoryOtherPurchaseRow(g.Row, g.Rows, p))).ToList();
                return new ProviderReferenceReportExport(true, Array.Empty<ProviderReferenceReportExportRow>(), Array.Empty<ProviderReferenceReportInventoryExportRow>(),
                    true, null, inventoryRows);
            }

            var plainRows = groups.SelectMany(g => PurchasesOf(g.Row).Select(p => ToOtherPurchaseRow(g.Row, p))).ToList();
            return new ProviderReferenceReportExport(false, Array.Empty<ProviderReferenceReportExportRow>(), Array.Empty<ProviderReferenceReportInventoryExportRow>(),
                true, plainRows, null);
        }

        private static ProviderReferenceReportOtherPurchaseExportRow ToOtherPurchaseRow(Entities.ProviderReferenceReport row, ProviderReferenceOtherPurchase? p) => new()
        {
            ProviderCode = row.ProviderCode,
            ProviderName = row.ProviderName,
            LineName = row.LineName,
            InternalReference = row.InternalReference,
            ItemName = row.ItemName,
            ReferenceCode = row.ReferenceCode,
            ReferenceName = row.ReferenceName,
            ProviderReferenceName = row.ProviderReferenceName ?? string.Empty,
            OtherProviderCode = p?.OtherProviderCode ?? string.Empty,
            OtherProviderName = p?.OtherProviderName ?? string.Empty,
            OrderNumber = p?.OrderNumber ?? string.Empty,
            RequestDate = p?.RequestDate,
            RequestedQuantity = p?.RequestedQuantity,
            ReceivedQuantity = p?.ReceivedQuantity,
            StatusName = p?.StatusName ?? string.Empty
        };

        private static ProviderReferenceReportInventoryOtherPurchaseExportRow ToInventoryOtherPurchaseRow(Entities.ProviderReferenceReport row,
            IEnumerable<Entities.ProviderReferenceReport> referenceRows, ProviderReferenceOtherPurchase? p) => new()
        {
            ProviderCode = row.ProviderCode,
            ProviderName = row.ProviderName,
            LineName = row.LineName,
            InternalReference = row.InternalReference,
            ItemName = row.ItemName,
            ReferenceCode = row.ReferenceCode,
            ReferenceName = row.ReferenceName,
            ProviderReferenceName = row.ProviderReferenceName ?? string.Empty,
            ConfirmedAmount = row.ConfirmedAmount,
            ReservedAmount = row.ReservedAmount,
            AvailableAmount = row.AvailableAmount,
            LocalWarehouse = Quantity(referenceRows, LocalWarehouseId),
            FreeZone = Quantity(referenceRows, FreeZoneWarehouseId),
            OtherProviderCode = p?.OtherProviderCode ?? string.Empty,
            OtherProviderName = p?.OtherProviderName ?? string.Empty,
            OrderNumber = p?.OrderNumber ?? string.Empty,
            RequestDate = p?.RequestDate,
            RequestedQuantity = p?.RequestedQuantity,
            ReceivedQuantity = p?.ReceivedQuantity,
            StatusName = p?.StatusName ?? string.Empty
        };

        private static ProviderReferenceReportExportRow ToRow(Entities.ProviderReferenceReport row) => new()
        {
            ProviderCode = row.ProviderCode,
            ProviderName = row.ProviderName,
            LineName = row.LineName,
            InternalReference = row.InternalReference,
            ItemName = row.ItemName,
            ReferenceCode = row.ReferenceCode,
            ReferenceName = row.ReferenceName,
            ProviderReferenceName = row.ProviderReferenceName ?? string.Empty
        };

        private static ProviderReferenceReportInventoryExportRow ToInventoryRow(Entities.ProviderReferenceReport row, IEnumerable<Entities.ProviderReferenceReport> referenceRows) => new()
        {
            ProviderCode = row.ProviderCode,
            ProviderName = row.ProviderName,
            LineName = row.LineName,
            InternalReference = row.InternalReference,
            ItemName = row.ItemName,
            ReferenceCode = row.ReferenceCode,
            ReferenceName = row.ReferenceName,
            ProviderReferenceName = row.ProviderReferenceName ?? string.Empty,
            ConfirmedAmount = row.ConfirmedAmount,
            ReservedAmount = row.ReservedAmount,
            AvailableAmount = row.AvailableAmount,
            LocalWarehouse = Quantity(referenceRows, LocalWarehouseId),
            FreeZone = Quantity(referenceRows, FreeZoneWarehouseId)
        };

        private static int Quantity(IEnumerable<Entities.ProviderReferenceReport> referenceRows, short warehouseId) =>
            referenceRows.FirstOrDefault(r => r.WarehouseId == warehouseId)?.Amount ?? 0;
    }
}
