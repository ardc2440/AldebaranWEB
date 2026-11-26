/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - T7
   SP_GET_PURCHASE_ORDER_REPORT: agrega UnitCost (costo unitario de la referencia), TotalValue (valor de las
   referencias), AdditionalCost (costos adicionales) y StatusOrder (estado). Filtros y demás columnas sin cambios.
   Requiere el script 01. Respaldo de la definición anterior en RQM_OC_PROFORMA_OBJECT_BACKUP
   (solo la primera vez) para la reversa.
   Script re-ejecutable. Reversa: Reversa\03 - Reversa costos en reporte de ordenes de compra.sql
   ===================================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.RQM_OC_PROFORMA_OBJECT_BACKUP') IS NULL
    CREATE TABLE dbo.RQM_OC_PROFORMA_OBJECT_BACKUP (OBJECT_NAME SYSNAME NOT NULL CONSTRAINT PK_RQM_OC_PROFORMA_OBJECT_BACKUP PRIMARY KEY,
        OBJECT_TYPE CHAR(2) NOT NULL, DEFINITION NVARCHAR(MAX) NOT NULL,
        BACKUP_DATE DATETIME NOT NULL CONSTRAINT DF_RQM_OC_PROFORMA_OBJECT_BACKUP_DATE DEFAULT (GETDATE()));
INSERT INTO dbo.RQM_OC_PROFORMA_OBJECT_BACKUP (OBJECT_NAME, OBJECT_TYPE, DEFINITION)
SELECT o.name, o.type, m.definition
  FROM sys.objects o JOIN sys.sql_modules m ON m.object_id = o.object_id
 WHERE o.name = 'SP_GET_PURCHASE_ORDER_REPORT'
   AND NOT EXISTS (SELECT 1 FROM dbo.RQM_OC_PROFORMA_OBJECT_BACKUP b WHERE b.OBJECT_NAME = o.name);
GO

CREATE OR ALTER PROCEDURE [dbo].[SP_GET_PURCHASE_ORDER_REPORT]
	@OrderNumber VARCHAR(10) = NULL,
	@CreationDateFrom DATE = NULL,
	@CreationDateTo DATE = NULL,
	@RequestDateFrom DATE = NULL,
	@RequestDateTo DATE = NULL,
	@ExpectedReceiptDateFrom DATE = NULL,
	@ExpectedReceiptDateTo DATE = NULL,	
	@ReferenceIds VARCHAR(MAX) = '',
	@ImportNumber VARCHAR(30) = NULL,
 	@EmbarkationPort VARCHAR(30) = NULL,
 	@ProformaNumber VARCHAR(30) = NULL,
 	@ProviderId INT = NULL,
 	@ForwarderId INT = NULL,
 	@ForwarderAgentId INT = NULL,
 	@ShipmentMethodId INT = NULL,
 	@WarehouseId INT = NULL,
	@StatusDocumentTypeId INT = NULL,
	@RequestedQuantityDifference BIT = 0
AS 
BEGIN 

	DECLARE @FilterReferences TABLE (ReferenceId INT)
	
	IF LEN(RTRIM(@ReferenceIds)) > 0
		INSERT INTO @FilterReferences
			 SELECT value FROM STRING_SPLIT(@ReferenceIds,',')
	ELSE
		INSERT INTO @FilterReferences
			 SELECT REFERENCE_ID 
			   FROM item_references

	SELECT a.PURCHASE_ORDER_ID OrderId, b.STATUS_DOCUMENT_TYPE_NAME StatusDocumentTypeName, a.ORDER_NUMBER OrderNumber, a.CREATION_DATE CreationDate, a.REQUEST_DATE RequestDate, a.EXPECTED_RECEIPT_DATE ExpectedReceiptDate, c.PROVIDER_NAME ProviderName,  
	       a.IMPORT_NUMBER ImportNumber, e.SHIPMENT_METHOD_NAME ShipmentMethodName, a.EMBARKATION_PORT EmbarkationPort, a.PROFORMA_NUMBER ProformaNumber, g.FORWARDER_NAME ForwarderName, 
		   CASE WHEN g.PHONE2 IS NULL AND g.PHONE1 IS NULL THEN NULL ELSE CONCAT_WS(',', g.PHONE1, g.PHONE2) END ForwarderPhone, g.FAX ForwarderFax, 
		   CASE WHEN g.MAIL1 IS NULL AND g.MAIL2 IS NULL THEN NULL ELSE CONCAT_WS(',', g.MAIL1, g.MAIL2) END ForwarderEmail,
		   f.FORWARDER_AGENT_NAME ForwarderAgentName, 		   
		   CASE WHEN f.PHONE2 IS NULL AND f.PHONE1 IS NULL THEN NULL ELSE CONCAT_WS(',', f.PHONE1, f.PHONE2) END AgentPhone, f.FAX AgentFax,
		   CASE WHEN f.EMAIL1 IS NULL AND f.EMAIL2 IS NULL THEN NULL ELSE CONCAT_WS(',', f.EMAIL1, f.EMAIL2) END AgentEmail,
		   i.WAREHOUSE_ID WarehouseId, i.WAREHOUSE_NAME WarehouseName, l.LINE_ID LineId, l.LINE_CODE LineCode, l.LINE_NAME LineName, k.ITEM_ID ItemId, k.ITEM_NAME ItemName, k.INTERNAL_REFERENCE InternalReference, 
		   j.REFERENCE_CODE ReferenceCode, j.REFERENCE_NAME ReferenceName, CASE b.STATUS_ORDER WHEN 2 THEN h.RECEIVED_QUANTITY ELSE h.REQUESTED_QUANTITY END Amount, 
		   k.WEIGHT * CASE b.STATUS_ORDER WHEN 2 THEN h.RECEIVED_QUANTITY ELSE h.REQUESTED_QUANTITY END Weight, 
		   k.VOLUME * CASE b.STATUS_ORDER WHEN 2 THEN h.RECEIVED_QUANTITY ELSE h.REQUESTED_QUANTITY END Volume, 
		   h.REQUESTED_QUANTITY RequestedAmount,
		   h.UNIT_COST UnitCost,
		   a.TOTAL_VALUE TotalValue,
		   a.ADDITIONAL_COST AdditionalCost,
		   b.STATUS_ORDER StatusOrder
       FROM purchase_orders a
	  JOIN status_document_types b ON b.STATUS_DOCUMENT_TYPE_ID = a.STATUS_DOCUMENT_TYPE_ID
	  JOIN providers c ON c.PROVIDER_ID = a.PROVIDER_ID
	  JOIN shipment_forwarder_agent_methods d ON d.SHIPMENT_FORWARDER_AGENT_METHOD_ID = a.SHIPMENT_FORWARDER_AGENT_METHOD_ID
      JOIN shipment_methods e ON e.SHIPMENT_METHOD_ID = d.SHIPMENT_METHOD_ID
	  JOIN forwarder_agents f ON f.FORWARDER_AGENT_ID = a.FORWARDER_AGENT_ID
	  JOIN forwarders g ON g.FORWARDER_ID = f.FORWARDER_ID
	  JOIN purchase_order_details h ON h.PURCHASE_ORDER_ID = a.PURCHASE_ORDER_ID
	  JOIN warehouses i ON i.WAREHOUSE_ID = h.WAREHOUSE_ID
	  JOIN item_references j ON j.REFERENCE_ID = h.REFERENCE_ID
	  JOIN items k ON k.ITEM_ID = j.ITEM_ID
	  JOIN lines l ON l.LINE_ID = k.LINE_ID
     WHERE EXISTS (SELECT 1 FROM @FilterReferences fr WHERE fr.ReferenceId = j.REFERENCE_ID)
	   AND (a.CREATION_DATE BETWEEN @CreationDateFrom AND @CreationDateTo OR @CreationDateFrom IS NULL)
	   AND (a.REQUEST_DATE BETWEEN @RequestDateFrom AND @RequestDateTo OR @RequestDateFrom IS NULL)
	   AND (a.EXPECTED_RECEIPT_DATE BETWEEN @ExpectedReceiptDateFrom AND @ExpectedReceiptDateTo OR @ExpectedReceiptDateFrom IS NULL)
	   AND (a.IMPORT_NUMBER LIKE '%'+@ImportNumber+'%' OR @ImportNumber IS NULL)
 	   AND (a.EMBARKATION_PORT LIKE '%'+@EmbarkationPort+'%' or @EmbarkationPort IS NULL)
 	   AND (a.PROFORMA_NUMBER LIKE '%'+@ProformaNumber+'%' OR @ProformaNumber IS NULL)
 	   AND (a.PROVIDER_ID = @ProviderId OR @ProviderId IS NULL)
 	   AND (g.FORWARDER_ID = @ForwarderId OR @ForwarderId IS NULL)
 	   AND (a.FORWARDER_AGENT_ID = @ForwarderAgentId OR @ForwarderAgentId IS NULL)
 	   AND (e.SHIPMENT_METHOD_ID = @ShipmentMethodId OR @ShipmentMethodId IS NULL)
 	   AND (i.WAREHOUSE_ID = @WarehouseId OR @WarehouseId IS NULL)
	   AND (a.ORDER_NUMBER LIKE '%'+@OrderNumber+'%' OR @OrderNumber IS NULL)
	   AND (a.STATUS_DOCUMENT_TYPE_ID = @StatusDocumentTypeId OR @StatusDocumentTypeId IS NULL)
	   AND (@RequestedQuantityDifference = 0 OR (@RequestedQuantityDifference = 1 AND h.REQUESTED_QUANTITY <> h.RECEIVED_QUANTITY))
END 
GO
