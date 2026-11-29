/* Pruebas de SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES: cada consulta debe devolver 0 diferencias. Solo lectura. */
SET NOCOUNT ON;
DECLARE @r TABLE (ProviderId INT, ReferenceId INT, PurchaseOrderId INT, OrderNumber VARCHAR(10), RequestDate DATE,
    OtherProviderId INT, OtherProviderCode VARCHAR(30), OtherProviderName VARCHAR(100), RequestedQuantity INT, ReceivedQuantity INT, StatusName VARCHAR(100));
INSERT INTO @r EXEC dbo.SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES;
-- P1: nunca el mismo proveedor; nunca canceladas
SELECT 'P1 mismo proveedor o cancelada' Prueba, COUNT(*) Diferencias FROM @r r JOIN purchase_orders o ON o.PURCHASE_ORDER_ID = r.PurchaseOrderId
 WHERE o.PROVIDER_ID = r.ProviderId OR o.STATUS_DOCUMENT_TYPE_ID = 3
UNION ALL -- P2: recibida solo en confirmadas
SELECT 'P2 recibida fuera de confirmadas', COUNT(*) FROM @r r JOIN purchase_orders o ON o.PURCHASE_ORDER_ID = r.PurchaseOrderId
 WHERE o.STATUS_DOCUMENT_TYPE_ID <> 2 AND r.ReceivedQuantity IS NOT NULL
UNION ALL -- P3: conteo de referencias con otros proveedores = consulta directa
SELECT 'P3 conteo (proveedor, referencia)', ABS((SELECT COUNT(*) FROM (SELECT DISTINCT ProviderId, ReferenceId FROM @r) x) -
   (SELECT COUNT(*) FROM provider_references pr WHERE EXISTS (SELECT 1 FROM purchase_order_details d JOIN purchase_orders o ON o.PURCHASE_ORDER_ID = d.PURCHASE_ORDER_ID
     WHERE d.REFERENCE_ID = pr.REFERENCE_ID AND o.PROVIDER_ID <> pr.PROVIDER_ID AND o.STATUS_DOCUMENT_TYPE_ID <> 3)))
UNION ALL -- P4: cantidad solicitada total = consulta directa
SELECT 'P4 suma solicitada', ABS((SELECT SUM(CAST(RequestedQuantity AS BIGINT)) FROM @r) -
   (SELECT SUM(CAST(d.REQUESTED_QUANTITY AS BIGINT)) FROM provider_references pr JOIN purchase_order_details d ON d.REFERENCE_ID = pr.REFERENCE_ID
      JOIN purchase_orders o ON o.PURCHASE_ORDER_ID = d.PURCHASE_ORDER_ID WHERE o.PROVIDER_ID <> pr.PROVIDER_ID AND o.STATUS_DOCUMENT_TYPE_ID <> 3));
-- P5: rango de fechas limita por REQUEST_DATE
DECLARE @f TABLE (ProviderId INT, ReferenceId INT, PurchaseOrderId INT, OrderNumber VARCHAR(10), RequestDate DATE,
    OtherProviderId INT, OtherProviderCode VARCHAR(30), OtherProviderName VARCHAR(100), RequestedQuantity INT, ReceivedQuantity INT, StatusName VARCHAR(100));
INSERT INTO @f EXEC dbo.SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES @PurchaseFrom = '2025-01-01', @PurchaseTo = '2025-12-31';
SELECT 'P5 rango de fechas' Prueba, (SELECT COUNT(*) FROM @f WHERE RequestDate NOT BETWEEN '2025-01-01' AND '2025-12-31') +
   ABS((SELECT COUNT(*) FROM @f) - (SELECT COUNT(*) FROM @r WHERE RequestDate BETWEEN '2025-01-01' AND '2025-12-31')) Diferencias;
