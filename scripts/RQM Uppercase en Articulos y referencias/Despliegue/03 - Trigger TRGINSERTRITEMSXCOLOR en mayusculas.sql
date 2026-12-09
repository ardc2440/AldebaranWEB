/* =====================================================================================
   RQM Uppercase - Artículos y referencias en MAYÚSCULAS
   03 - TRGINSERTRITEMSXCOLOR (item_references, AFTER INSERT, UPDATE, DELETE)
   -------------------------------------------------------------------------------------
   Cambios frente a la versión vigente (respaldada por el script 01):
   1. Al insertar o editar una referencia, deja en MAYÚSCULAS en item_references:
      REFERENCE_CODE, PROVIDER_REFERENCE_CODE, REFERENCE_NAME y PROVIDER_REFERENCE_NAME
      (NOTES no). Solo actualiza si el valor difiere en comparación binaria.
   2. Lo que se encola hacia las páginas promocionales (RITEMSXCOLOR, REXISTENCIAS.Color)
      sale con UPPER(): un solo envío por guardado, ya en MAYÚSCULAS.
   3. TRIGGER_NESTLEVEL: protege contra doble envío si RECURSIVE_TRIGGERS = ON.
   El UPDATE del punto 1 dispara en cascada Trg_Homologation (compara con collation CI:
   no hace nada), Trg_Minimum_Quantity_Alarm y Trg_Out_Of_Stock_Alarm (solo reaccionan
   a columnas de cantidad/estado: no hacen nada). TRGINSERTREFERENCESWAREHOUSE es solo
   INSERT y no se dispara.
   El resto de la lógica es idéntica a la versión vigente.
   Requiere el script 01. Reversa: Reversa\03 - Reversa trigger TRGINSERTRITEMSXCOLOR.sql
   ===================================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.RQM_UPPERCASE_OBJECT_BACKUP WHERE OBJECT_NAME = 'TRGINSERTRITEMSXCOLOR')
    THROW 50001, 'Ejecute primero el script 01: no hay respaldo de TRGINSERTRITEMSXCOLOR.', 1;
GO

CREATE OR ALTER TRIGGER [dbo].[TRGINSERTRITEMSXCOLOR]
   ON  [dbo].[item_references]
   AFTER INSERT, UPDATE, DELETE
AS 
BEGIN
	SET NOCOUNT ON;

	/* RQM Uppercase: evita doble envio si el UPDATE de abajo vuelve a disparar este trigger */
	IF TRIGGER_NESTLEVEL(@@PROCID) > 1
		RETURN;

	/* RQM Uppercase: normaliza en MAYUSCULAS los campos de texto de la referencia (excepto NOTES) */
	IF EXISTS (SELECT 1 FROM INSERTED)
		UPDATE a
		   SET REFERENCE_CODE          = UPPER(a.REFERENCE_CODE),
		       PROVIDER_REFERENCE_CODE = UPPER(a.PROVIDER_REFERENCE_CODE),
		       REFERENCE_NAME          = UPPER(a.REFERENCE_NAME),
		       PROVIDER_REFERENCE_NAME = UPPER(a.PROVIDER_REFERENCE_NAME)
		  FROM dbo.item_references a
		  JOIN INSERTED b ON b.REFERENCE_ID = a.REFERENCE_ID
		 WHERE a.REFERENCE_CODE          COLLATE Latin1_General_BIN <> UPPER(a.REFERENCE_CODE)          COLLATE Latin1_General_BIN
		    OR a.PROVIDER_REFERENCE_CODE COLLATE Latin1_General_BIN <> UPPER(a.PROVIDER_REFERENCE_CODE) COLLATE Latin1_General_BIN
		    OR a.REFERENCE_NAME          COLLATE Latin1_General_BIN <> UPPER(a.REFERENCE_NAME)          COLLATE Latin1_General_BIN
		    OR a.PROVIDER_REFERENCE_NAME COLLATE Latin1_General_BIN <> UPPER(a.PROVIDER_REFERENCE_NAME) COLLATE Latin1_General_BIN;

	DECLARE @oldActivo bit = (SELECT IS_ACTIVE FROM DELETED)
	DECLARE @newActivo bit = (SELECT IS_ACTIVE FROM INSERTED)
		
	/* Se esta realizando la eliminacion del registro o se esta inactivando el item */
	IF (@oldActivo IS NOT NULL AND ISNULL(@newActivo,0) = 0)
	BEGIN 
		INSERT INTO RITEMSXCOLOR(IDITEMXCOLOR, ACCION)
			 SELECT REFERENCE_ID, 'D' 
			   FROM DELETED		
			   
		IF (@newActivo = 0)
		BEGIN      
			/* eliminar todas las existencias en bodega del item */
			INSERT INTO REXISTENCIAS (IdItemxColor, IdItem, IdBodega, Cantidad, Color, bodega, Accion)
                     SELECT b.REFERENCE_ID, b.ITEM_ID, d.WAREHOUSE_ID, a.QUANTITY, UPPER(b.REFERENCE_NAME), d.WAREHOUSE_NAME, 'D' 
                       FROM REFERENCES_WAREHOUSE a
                       JOIN WAREHOUSES d ON d.WAREHOUSE_ID = a.WAREHOUSE_ID	
									    AND d.IS_CATALOG_VISIBLE = 1 
					   JOIN INSERTED b ON b.REFERENCE_ID = a.REFERENCE_ID
                      WHERE EXISTS (SELECT 1 FROM ITEMS c 
									 WHERE c.ITEM_ID = b.ITEM_ID
									   AND c.IS_ACTIVE = 1
									   AND c.IS_CATALOG_VISIBLE = 1)
                   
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
				   AND EXISTS (SELECT 1 FROM INSERTED f
								JOIN ITEMS c ON c.ITEM_ID = f.ITEM_ID
								            AND c.IS_ACTIVE = 1
											AND c.IS_CATALOG_VISIBLE = 1
								WHERE f.REFERENCE_ID = a.REFERENCE_ID)	
		END
	END 
	ELSE		
		/* el item esta activo o se esta activando */
		IF (@newActivo = 1)
		BEGIN
			/* siempre se actualiza la referncia cuando esta activo */
			INSERT INTO RITEMSXCOLOR (IDITEMXCOLOR, IDITEM, REFITEMXCOLOR, REFINTITEMXCOLOR, NOMCOLOR, NOMITEMXCOLORPROV, OBSERVACIONES,
                                          COLOR, CANTPEDIDA, CANTIDAD, CANTRESERVADA, CANTPEDIDAPAN, CANTRESERVADAPAN, CANTIDADPAN, ACTIVO,
                                          AGOTADO, CANTPROCESO, Accion)
                     SELECT a.REFERENCE_ID, a.ITEM_ID, UPPER(a.REFERENCE_CODE), UPPER(a.PROVIDER_REFERENCE_CODE), UPPER(a.REFERENCE_NAME), UPPER(a.PROVIDER_REFERENCE_NAME), a.NOTES,
                            UPPER(a.REFERENCE_NAME), a.ORDERED_QUANTITY, a.INVENTORY_QUANTITY, a.RESERVED_QUANTITY, 0, 0, 0, CASE A.IS_ACTIVE WHEN 0 THEN 'N' WHEN 1 THEN 'S' ELSE NULL END,
                            CASE a.IS_SOLD_OUT WHEN 0 THEN 'N' WHEN 1 THEN 'S' ELSE NULL END, a.WORK_IN_PROCESS_QUANTITY, 'I'
                       FROM INSERTED a 
					   JOIN ITEMS b ON b.ITEM_ID = a.ITEM_ID
							       AND b.IS_ACTIVE = 1
							       AND b.IS_CATALOG_VISIBLE = 1
                       WHERE a.IS_ACTIVE = 1
                       
			/* solo si se esta activando se envia la creacion de todos los hijos del item */
			IF (@oldActivo <> @newActivo)
			BEGIN
				/* insertar todas las existencias en bodega del item */
				INSERT INTO REXISTENCIAS (IdItemxColor, IdItem, IdBodega, Cantidad, Color, bodega, Accion)
                     SELECT b.REFERENCE_ID, b.ITEM_ID, d.WAREHOUSE_ID, a.QUANTITY, UPPER(b.REFERENCE_NAME), d.WAREHOUSE_NAME, 'I' 
                       FROM REFERENCES_WAREHOUSE a
                       JOIN WAREHOUSES d ON d.WAREHOUSE_ID = a.WAREHOUSE_ID	
									    AND d.IS_CATALOG_VISIBLE = 1 
					   JOIN INSERTED b ON b.REFERENCE_ID = a.REFERENCE_ID
                      WHERE EXISTS (SELECT 1 FROM ITEMS c 
									 WHERE c.ITEM_ID = b.ITEM_ID
									   AND c.IS_ACTIVE = 1
									   AND c.IS_CATALOG_VISIBLE = 1)

				/* insertar todas las ordenes en transito del item */
				INSERT INTO STRANSITO (IDITEMTRANSITO, FECHAESTRECIBO, CANTIDADREC, FECHA, ACTIVIDAD, IDITEMXCOLOR, Accion)
                     SELECT PURCHASE_ORDER_DETAIL_ID, b.EXPECTED_RECEIPT_DATE, a.REQUESTED_QUANTITY, e.EXECUTION_DATE, ISNULL(e.ACTIVITY_DESCRIPTION,''), a.REFERENCE_ID, 'I'
                       FROM PURCHASE_ORDER_DETAILS a
                       JOIN PURCHASE_ORDERS b ON b.PURCHASE_ORDER_ID = a.PURCHASE_ORDER_ID
                       JOIN STATUS_DOCUMENT_TYPES g ON g.STATUS_DOCUMENT_TYPE_ID = b.STATUS_DOCUMENT_TYPE_ID
												   AND g.STATUS_ORDER = 1
					   				   
					   LEFT JOIN PURCHASE_ORDER_ACTIVITIES e ON e.PURCHASE_ORDER_ID= b.PURCHASE_ORDER_ID					   
                      WHERE EXISTS (SELECT 1 FROM WAREHOUSES h 
					 				 WHERE h.WAREHOUSE_ID = a.WAREHOUSE_ID  
									   AND h.IS_CATALOG_VISIBLE = 1)   
					    AND EXISTS (SELECT 1 FROM INSERTED d 
									  JOIN ITEMS c ON c.ITEM_ID = d.ITEM_ID
												  AND c.IS_ACTIVE = 1
												  AND c.IS_CATALOG_VISIBLE = 1
									 WHERE d.REFERENCE_ID = a.REFERENCE_ID)
			END 
		END
END
GO
