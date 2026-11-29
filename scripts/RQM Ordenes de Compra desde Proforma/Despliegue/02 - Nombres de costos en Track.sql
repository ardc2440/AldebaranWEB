/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - T2
   LOG_TRACK_FIELD_NAMES: nombre de usuario de los campos de costo en el Track.
   Script re-ejecutable. Reversa: Reversa\02 - Reversa nombres de costos en Track.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_FIELD_NAMES WHERE ENTITY_NAME = '' AND FIELD_NAME = 'UnitCost')
    INSERT INTO dbo.LOG_TRACK_FIELD_NAMES (ENTITY_NAME, FIELD_NAME, DISPLAY_NAME, IS_TECHNICAL)
    VALUES ('', 'UnitCost', N'Costo unitario', 0);
IF NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_FIELD_NAMES WHERE ENTITY_NAME = '' AND FIELD_NAME = 'TotalValue')
    INSERT INTO dbo.LOG_TRACK_FIELD_NAMES (ENTITY_NAME, FIELD_NAME, DISPLAY_NAME, IS_TECHNICAL)
    VALUES ('', 'TotalValue', N'Valor total', 0);
IF NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_FIELD_NAMES WHERE ENTITY_NAME = '' AND FIELD_NAME = 'AdditionalCost')
    INSERT INTO dbo.LOG_TRACK_FIELD_NAMES (ENTITY_NAME, FIELD_NAME, DISPLAY_NAME, IS_TECHNICAL)
    VALUES ('', 'AdditionalCost', N'Costos adicionales', 0);
GO
