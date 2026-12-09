/* =====================================================================================
   RQM Uppercase - Pruebas desde el sitio Aldebaran.Web (con los triggers 02 y 03 desplegados)
   -------------------------------------------------------------------------------------
   Casos (anotar el ITEM_ID / REFERENCE_ID de cada uno):
     S1. Crear artículo con nombre, referencia interna y nombre de proveedor en minúsculas
         (incluir ñ y tildes). El sitio NO debe mostrar error al guardar.
     S2. Crear una referencia a ese artículo con código y nombre en minúsculas. Sin error.
     S3. Editar un artículo existente cambiando solo NOTES. Sin error; NOTES conserva sus minúsculas.
     S4. Editar el nombre de una referencia existente a minúsculas. Sin error.
     S5. Inactivar y volver a activar una referencia. Sin error.
     S6. Volver a abrir los registros de S1 a S4: deben verse en MAYÚSCULAS.
   Después de los casos, ejecutar esta consulta con los ids anotados.
   Esperado: valores en MAYÚSCULAS en tabla y en cola, y UN envío por cada guardado.
   ===================================================================================== */
DECLARE @ItemId INT = 0;       -- ITEM_ID de S1
DECLARE @ReferenceId INT = 0;  -- REFERENCE_ID de S2 o S4

SELECT 'items' AS ORIGEN, ITEM_ID AS ID, INTERNAL_REFERENCE, ITEM_NAME, PROVIDER_REFERENCE, PROVIDER_ITEM_NAME, NOTES
  FROM dbo.items WHERE ITEM_ID = @ItemId;

SELECT 'item_references' AS ORIGEN, REFERENCE_ID AS ID, REFERENCE_CODE, PROVIDER_REFERENCE_CODE, REFERENCE_NAME, PROVIDER_REFERENCE_NAME, NOTES
  FROM dbo.item_references WHERE REFERENCE_ID = @ReferenceId;

-- Un registro por guardado del artículo (ID consecutivos, sin duplicados de la misma operación)
SELECT TOP 20 ID, IDITEM, REFINTERNA, NOMITEM, NOMITEMPROV, ACCION
  FROM dbo.RITEMS WHERE IDITEM = @ItemId ORDER BY ID DESC;

SELECT TOP 20 ID, IDITEMXCOLOR, IDITEM, REFITEMXCOLOR, NOMCOLOR, NOMITEMXCOLORPROV, ACCION
  FROM dbo.RITEMSXCOLOR WHERE IDITEMXCOLOR = @ReferenceId ORDER BY ID DESC;

-- Registros encolados con minúsculas entre los últimos 500 de RITEMS (esperado: 0 tras desplegar 02 y ejecutar 05)
SELECT COUNT(*) AS RITEMS_CON_MINUSCULA
  FROM dbo.RITEMS
 WHERE ID > (SELECT MAX(ID) - 500 FROM dbo.RITEMS)
   AND (NOMITEM COLLATE Latin1_General_BIN <> UPPER(NOMITEM) COLLATE Latin1_General_BIN
     OR REFINTERNA COLLATE Latin1_General_BIN <> UPPER(REFINTERNA) COLLATE Latin1_General_BIN);
