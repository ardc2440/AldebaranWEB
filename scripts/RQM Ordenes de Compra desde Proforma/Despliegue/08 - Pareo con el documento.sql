/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - T15b
   Pareo entre el documento y la OC temporal en la revisión lado a lado:
   - TEMPORARY_PURCHASE_ORDERS.READ_CONTENT: filas del documento tal como se leyeron (JSON), para la vista
     "Como se leyó" sin volver a leer el archivo.
   - TEMPORARY_PURCHASE_ORDER_DETAILS.SOURCE_ROWS: filas del documento (base 1) de donde salió cada línea.
   Re-ejecutable. Reversa: Reversa\08 - Reversa pareo con el documento.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDERS', 'READ_CONTENT') IS NULL
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDERS ADD READ_CONTENT NVARCHAR(MAX) NULL;
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDER_DETAILS', 'SOURCE_ROWS') IS NULL
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDER_DETAILS ADD SOURCE_ROWS VARCHAR(200) NULL;
GO
INSERT INTO dbo.LOG_TRACK_FIELD_NAMES (ENTITY_NAME, FIELD_NAME, DISPLAY_NAME, IS_TECHNICAL)
SELECT v.E, v.F, v.D, v.T
  FROM (VALUES ('', 'ReadContent', N'Contenido leído de la proforma', 1),
               ('', 'SourceRows', N'Filas de la proforma', 0)) v(E, F, D, T)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_FIELD_NAMES x WHERE x.ENTITY_NAME = v.E AND x.FIELD_NAME = v.F);
GO
SELECT COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDERS', 'READ_CONTENT') AS READ_CONTENT, COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDER_DETAILS', 'SOURCE_ROWS') AS SOURCE_ROWS;
