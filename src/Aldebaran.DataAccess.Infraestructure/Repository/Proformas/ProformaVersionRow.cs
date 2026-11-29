namespace Aldebaran.DataAccess.Infraestructure.Repository.Proformas
{
    /// <summary>Versión cargada de una proforma (proveedor + número) con el estado de su OC.</summary>
    public sealed record ProformaVersionRow(int TemporaryPurchaseOrderId, string Status, short VersionNumber, int? PurchaseOrderId, int? AdjustsPurchaseOrderId,
                                            string? PurchaseOrderNumber, int? PurchaseOrderStatusOrder, string? PurchaseOrderStatusName,
                                            string OriginalFileName, string FileName, DateTime CreationDate, DateTime? ClosingDate, string? ClosingReason);
}
