/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - Reversa T15b
   Quita READ_CONTENT y SOURCE_ROWS. Ejecutar antes de las reversas 07 y 04.
   ===================================================================================== */
SET NOCOUNT ON;
GO
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDERS', 'READ_CONTENT') IS NOT NULL ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDERS DROP COLUMN READ_CONTENT;
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDER_DETAILS', 'SOURCE_ROWS') IS NOT NULL ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDER_DETAILS DROP COLUMN SOURCE_ROWS;
GO
DELETE FROM dbo.LOG_TRACK_FIELD_NAMES WHERE ENTITY_NAME = '' AND FIELD_NAME IN ('ReadContent', 'SourceRows');
GO
