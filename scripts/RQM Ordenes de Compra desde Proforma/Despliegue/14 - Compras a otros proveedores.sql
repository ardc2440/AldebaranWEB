/* =====================================================================================
   RQM Compras a Otros Proveedores en Reporte Referencias x Proveedor - C1
   SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES: órdenes de compra de las referencias del
   proveedor consultado hechas a OTROS proveedores (Opción B; incluye la Opción A).
   -------------------------------------------------------------------------------------
   - No modifica SP_GET_PROVIDER_REFERENCE_REPORT (el reporte sin la opción queda igual y no
     se toca un objeto que debe sincronizarse con producción).
   - Una fila por (proveedor consultado, referencia, OC a otro proveedor).
   - Solo OC no canceladas (estado <> Cancelada). Cantidad recibida solo para OC Confirmadas.
   - @PurchaseFrom / @PurchaseTo opcionales, sobre la fecha de solicitud (REQUEST_DATE).
   - @ProviderId NULL = todos los proveedores (cada uno contra los demás).
   Script re-ejecutable. Reversa: Reversa\14 - Reversa compras a otros proveedores.sql
   ===================================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE dbo.SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES
    @ProviderId   INT  = NULL,
    @PurchaseFrom DATE = NULL,
    @PurchaseTo   DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Order     SMALLINT = (SELECT DOCUMENT_TYPE_ID FROM dbo.document_types WHERE DOCUMENT_TYPE_CODE = 'O');
    DECLARE @Cancelled SMALLINT = (SELECT STATUS_DOCUMENT_TYPE_ID FROM dbo.status_document_types WHERE DOCUMENT_TYPE_ID = @Order AND STATUS_ORDER = 3);
    DECLARE @Confirmed SMALLINT = (SELECT STATUS_DOCUMENT_TYPE_ID FROM dbo.status_document_types WHERE DOCUMENT_TYPE_ID = @Order AND STATUS_ORDER = 2);

    SELECT pr.PROVIDER_ID                 ProviderId,
           d.REFERENCE_ID                 ReferenceId,
           o.PURCHASE_ORDER_ID            PurchaseOrderId,
           o.ORDER_NUMBER                 OrderNumber,
           o.REQUEST_DATE                 RequestDate,
           op.PROVIDER_ID                 OtherProviderId,
           op.PROVIDER_CODE               OtherProviderCode,
           op.PROVIDER_NAME               OtherProviderName,
           SUM(d.REQUESTED_QUANTITY)      RequestedQuantity,
           CASE WHEN o.STATUS_DOCUMENT_TYPE_ID = @Confirmed THEN SUM(d.RECEIVED_QUANTITY) END ReceivedQuantity,
           s.STATUS_DOCUMENT_TYPE_NAME    StatusName
      FROM dbo.provider_references pr
      JOIN dbo.purchase_order_details d ON d.REFERENCE_ID = pr.REFERENCE_ID
      JOIN dbo.purchase_orders o        ON o.PURCHASE_ORDER_ID = d.PURCHASE_ORDER_ID
                                       AND o.PROVIDER_ID <> pr.PROVIDER_ID
      JOIN dbo.providers op             ON op.PROVIDER_ID = o.PROVIDER_ID
      JOIN dbo.status_document_types s  ON s.STATUS_DOCUMENT_TYPE_ID = o.STATUS_DOCUMENT_TYPE_ID
     WHERE (@ProviderId IS NULL OR pr.PROVIDER_ID = @ProviderId)
       AND o.STATUS_DOCUMENT_TYPE_ID <> @Cancelled
       AND (@PurchaseFrom IS NULL OR o.REQUEST_DATE >= @PurchaseFrom)
       AND (@PurchaseTo   IS NULL OR o.REQUEST_DATE <= @PurchaseTo)
     GROUP BY pr.PROVIDER_ID, d.REFERENCE_ID, o.PURCHASE_ORDER_ID, o.ORDER_NUMBER, o.REQUEST_DATE,
              o.STATUS_DOCUMENT_TYPE_ID, op.PROVIDER_ID, op.PROVIDER_CODE, op.PROVIDER_NAME, s.STATUS_DOCUMENT_TYPE_NAME
     ORDER BY pr.PROVIDER_ID, d.REFERENCE_ID, op.PROVIDER_NAME, o.REQUEST_DATE DESC, o.ORDER_NUMBER
    OPTION (RECOMPILE);
END
GO
/* ---------- Verificación ---------- */
SELECT p.name AS Parametro FROM sys.parameters p WHERE p.object_id = OBJECT_ID('dbo.SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES') ORDER BY p.parameter_id;
GO
