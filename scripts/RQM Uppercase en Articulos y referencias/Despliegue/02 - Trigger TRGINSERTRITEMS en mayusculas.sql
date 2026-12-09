/* =====================================================================================
   RQM Uppercase - Artículos y referencias en MAYÚSCULAS
   02 - TRGINSERTRITEMS (items, AFTER INSERT, UPDATE, DELETE)
   -------------------------------------------------------------------------------------
   Cambios frente a la versión vigente (respaldada por el script 01):
   1. Al insertar o editar un artículo, deja en MAYÚSCULAS en la tabla items:
      INTERNAL_REFERENCE, ITEM_NAME, PROVIDER_REFERENCE y PROVIDER_ITEM_NAME (NOTES no).
      Solo actualiza si el valor difiere en comparación binaria (la collation es CI).
   2. Lo que se encola hacia las páginas promocionales (RITEMS, RITEMSXCOLOR,
      REXISTENCIAS.Color) sale con UPPER(): un solo envío por guardado, ya en MAYÚSCULAS.
   3. TRIGGER_NESTLEVEL: si el UPDATE del punto 1 llegara a disparar de nuevo este
      trigger (RECURSIVE_TRIGGERS = ON), la segunda ejecución sale sin encolar nada.
   El resto de la lógica es idéntica a la versión vigente.
   Requiere el script 01. Reversa: Reversa\02 - Reversa trigger TRGINSERTRITEMS.sql
   ===================================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.RQM_UPPERCASE_OBJECT_BACKUP WHERE OBJECT_NAME = 'TRGINSERTRITEMS')
    THROW 50001, 'Ejecute primero el script 01: no hay respaldo de TRGINSERTRITEMS.', 1;
GO

CREATE OR ALTER TRIGGER [dbo].[TRGINSERTRITEMS]
   ON  [dbo].[items]
   AFTER INSERT, UPDATE, DELETE
AS 
BEGIN
	SET NOCOUNT ON;

	/* RQM Uppercase: evita doble envio si el UPDATE de abajo vuelve a disparar este trigger */
	IF TRIGGER_NESTLEVEL(@@PROCID) > 1
		RETURN;

	/* RQM Uppercase: normaliza en MAYUSCULAS los campos de texto del articulo (excepto NOTES) */
	IF EXISTS (SELECT 1 FROM INSERTED)
		UPDATE a
		   SET INTERNAL_REFERENCE = UPPER(a.INTERNAL_REFERENCE),
		       ITEM_NAME          = UPPER(a.ITEM_NAME),
		       PROVIDER_REFERENCE = UPPER(a.PROVIDER_REFERENCE),
		       PROVIDER_ITEM_NAME = UPPER(a.PROVIDER_ITEM_NAME)
		  FROM dbo.items a
		  JOIN INSERTED b ON b.ITEM_ID = a.ITEM_ID
		 WHERE a.INTERNAL_REFERENCE COLLATE Latin1_General_BIN <> UPPER(a.INTERNAL_REFERENCE) COLLATE Latin1_General_BIN
		    OR a.ITEM_NAME          COLLATE Latin1_General_BIN <> UPPER(a.ITEM_NAME)          COLLATE Latin1_General_BIN
		    OR a.PROVIDER_REFERENCE COLLATE Latin1_General_BIN <> UPPER(a.PROVIDER_REFERENCE) COLLATE Latin1_General_BIN
		    OR a.PROVIDER_ITEM_NAME COLLATE Latin1_General_BIN <> UPPER(a.PROVIDER_ITEM_NAME) COLLATE Latin1_General_BIN;

	DECLARE @oldActivo bit = (SELECT IS_ACTIVE FROM DELETED)
	DECLARE @newActivo bit = (SELECT IS_ACTIVE FROM INSERTED)
	DECLARE @oldVisible bit = (SELECT IS_CATALOG_VISIBLE FROM DELETED)
	DECLARE @newVisible bit = (SELECT IS_CATALOG_VISIBLE FROM INSERTED)
	
	/* Se esta realizando la eliminacion del registro o se esta inactivando el item */
	IF ((@oldActivo IS NOT NULL AND ISNULL(@newActivo,0) = 0) OR (@oldVisible = 1 and @newVisible = 0))
	BEGIN 
		INSERT INTO RITEMS(IDITEM, ACCION)
			 SELECT ITEM_ID, 'D' 
			   FROM DELETED		
			   
		IF (@newActivo = 0 or @newVisible = 0)
		BEGIN
			/* eliminar todas las referencias del item */
			INSERT INTO RITEMSXCOLOR (IDITEMXCOLOR, Accion)
                SELECT a.REFERENCE_ID, 'D'
                  FROM ITEM_REFERENCES a                
				  JOIN INSERTED b ON b.ITEM_ID = a.ITEM_ID
                 WHERE a.IS_ACTIVE = 1
                   
			/* eliminar todas las existencias en bodega del item */
			INSERT INTO REXISTENCIAS (IdItemxColor, IdItem, IdBodega, Cantidad, Color, bodega, Accion)
                 SELECT a.REFERENCE_ID, b.ITEM_ID, a.WAREHOUSE_ID, a.QUANTITY, UPPER(b.REFERENCE_NAME), d.WAREHOUSE_NAME, 'D' 
                   FROM REFERENCES_WAREHOUSE a
                   JOIN ITEM_REFERENCES b ON b.REFERENCE_ID = a.REFERENCE_ID
										 AND b.IS_ACTIVE = 1
                   JOIN INSERTED c ON c.ITEM_ID = b.ITEM_ID                  
				   JOIN WAREHOUSES d ON d.WAREHOUSE_ID = a.WAREHOUSE_ID
				                    AND d.IS_CATALOG_VISIBLE = 1 

			/* eliminar todas las ordenes en transito del item */
			INSERT INTO STRANSITO (IDITEMTRANSITO, Accion)
                SELECT PURCHASE_ORDER_DETAIL_ID, 'D'
                  FROM PURCHASE_ORDER_DETAILS a
                  JOIN PURCHASE_ORDERS b ON b.PURCHASE_ORDER_ID = a.PURCHASE_ORDER_ID
                  JOIN STATUS_DOCUMENT_TYPES g ON g.STATUS_DOCUMENT_TYPE_ID = b.STATUS_DOCUMENT_TYPE_ID
											  AND g.STATUS_ORDER = 1 
                 WHERE EXISTS (SELECT 1 FROM WAREHOUSES h 
						  	 	WHERE h.WAREHOUSE_ID = a.WAREHOUSE_ID  
								  AND h.IS_CATALOG_VISIBLE = 1)
				   AND EXISTS (SELECT 1 FROM ITEM_REFERENCES c
								 JOIN INSERTED f ON f.ITEM_ID = c.ITEM_ID
								WHERE c.REFERENCE_ID = a.REFERENCE_ID				  
								  AND c.IS_ACTIVE = 1)
		END
	END 
	ELSE		
		/* el item esta activo o se esta activando */
		IF (@newActivo = 1 AND @newVisible = 1) 
		BEGIN
			/* siempre se actualiza el item cuando esta activo */
			INSERT INTO RITEMS (IDITEM, IDLINEA, REFINTERNA, NOMITEM, REFPROVEEDOR, NOMITEMPROV, COSTOFOB, IDMONEDA, OBSERVACIONES, INVENTARIOEXT, COSTOCIF, VOLUMEN, 
									PESO, IDUNIDADFOB, IDUNIDADCIF, PRODNAC, ACTIVO, CATALOGOVISIBLE, Accion)
				 SELECT ITEM_ID, a.LINE_ID, UPPER(INTERNAL_REFERENCE), UPPER(ITEM_NAME), UPPER(PROVIDER_REFERENCE), UPPER(PROVIDER_ITEM_NAME),
						FOB_COST, CURRENCY_ID, NOTES,
						CASE WHEN IS_EXTERNAL_INVENTORY = 0 THEN 'N' WHEN IS_EXTERNAL_INVENTORY = 1 THEN 'S' ELSE NULL END, /* se transforman ya que en la base de integracion los tipos de dato son diferentes */ 
						CIF_COST, VOLUME, WEIGHT, FOB_MEASURE_UNIT_ID, CIF_MEASURE_UNIT_ID, 
						CASE WHEN IS_DOMESTIC_PRODUCT = 0 THEN 'N' WHEN IS_DOMESTIC_PRODUCT = 1 THEN 'S' ELSE NULL END, /* se transforman ya que en la base de integracion los tipos de dato son diferentes */ 
						CASE WHEN a.IS_ACTIVE = 0 THEN 'N' WHEN a.IS_ACTIVE = 1 THEN 'S' ELSE NULL END, /* se transforman ya que en la base de integracion los tipos de dato son diferentes */ 
						CASE WHEN a.IS_CATALOG_VISIBLE = 0 THEN 'N' WHEN a.IS_CATALOG_VISIBLE = 1 THEN 'S' ELSE NULL END, /* se transforman ya que en la base de integracion los tipos de dato son diferentes */ 
						'I'
				   FROM INSERTED a 				 
			
			/* insertar todas las referencias del item */
			INSERT INTO RITEMSXCOLOR (IDITEMXCOLOR, IDITEM, REFITEMXCOLOR, REFINTITEMXCOLOR, NOMCOLOR, NOMITEMXCOLORPROV, OBSERVACIONES,
                                      COLOR, CANTPEDIDA, CANTIDAD, CANTRESERVADA, CANTPEDIDAPAN, CANTRESERVADAPAN, CANTIDADPAN, ACTIVO,
                                      AGOTADO, CANTPROCESO, Accion)
                 SELECT a.REFERENCE_ID, a.ITEM_ID, UPPER(a.REFERENCE_CODE), UPPER(a.PROVIDER_REFERENCE_CODE), UPPER(a.REFERENCE_NAME), UPPER(a.PROVIDER_REFERENCE_NAME), a.NOTES,
                        UPPER(a.REFERENCE_NAME), a.ORDERED_QUANTITY, a.INVENTORY_QUANTITY, a.RESERVED_QUANTITY, 0, 0, 0, CASE A.IS_ACTIVE WHEN 0 THEN 'N' WHEN 1 THEN 'S' ELSE NULL END,
                        CASE a.IS_SOLD_OUT WHEN 0 THEN 'N' WHEN 1 THEN 'S' ELSE NULL END, a.WORK_IN_PROCESS_QUANTITY, 'I'
                   FROM ITEM_REFERENCES a                
                   JOIN INSERTED c ON c.ITEM_ID = a.ITEM_ID
                  WHERE a.IS_ACTIVE = 1                    

			/* insertar todas las existencias en bodega del item */
			INSERT INTO REXISTENCIAS (IdItemxColor, IdItem, IdBodega, Cantidad, Color, bodega, Accion)
                 SELECT a.REFERENCE_ID, b.ITEM_ID, a.WAREHOUSE_ID, a.QUANTITY, UPPER(b.REFERENCE_NAME), d.WAREHOUSE_NAME, 'I' 
                   FROM REFERENCES_WAREHOUSE a
                   JOIN ITEM_REFERENCES b ON b.REFERENCE_ID = a.REFERENCE_ID
										 AND b.IS_ACTIVE = 1
                   JOIN INSERTED c ON c.ITEM_ID = b.ITEM_ID                  
				   JOIN WAREHOUSES d ON d.WAREHOUSE_ID = a.WAREHOUSE_ID
				                    AND d.IS_CATALOG_VISIBLE = 1 
				   
			/* insertar todas las ordenes en transito del item */
			INSERT INTO STRANSITO (IDITEMTRANSITO, FECHAESTRECIBO, CANTIDADREC, FECHA, ACTIVIDAD, IDITEMXCOLOR, Accion)
                 SELECT a.PURCHASE_ORDER_DETAIL_ID, b.EXPECTED_RECEIPT_DATE, a.REQUESTED_QUANTITY, e.EXECUTION_DATE, ISNULL(e.ACTIVITY_DESCRIPTION,''), a.REFERENCE_ID, 'I'
                   FROM PURCHASE_ORDER_DETAILS a
                   JOIN PURCHASE_ORDERS b ON b.PURCHASE_ORDER_ID = a.PURCHASE_ORDER_ID
				   LEFT JOIN PURCHASE_ORDER_ACTIVITIES e ON e.PURCHASE_ORDER_ID= b.PURCHASE_ORDER_ID
				   JOIN STATUS_DOCUMENT_TYPES g ON g.STATUS_DOCUMENT_TYPE_ID = b.STATUS_DOCUMENT_TYPE_ID
											   AND g.STATUS_ORDER = 1	
                  WHERE EXISTS (SELECT 1 FROM ITEM_REFERENCES c 
								  JOIN INSERTED d ON d.ITEM_ID = c.ITEM_ID
								 WHERE c.REFERENCE_ID = a.REFERENCE_ID
								   AND c.IS_ACTIVE = 1) 
                    AND EXISTS (SELECT 1 FROM WAREHOUSES h 
					 			 WHERE h.WAREHOUSE_ID = a.WAREHOUSE_ID  
								   AND h.IS_CATALOG_VISIBLE = 1)    
		END
END
GO
