/* RQM Órdenes de Compra desde Proforma - Reversa del parámetro de bodega de proformas. Re-ejecutable. */
SET NOCOUNT ON;
GO
DELETE FROM dbo.SYSTEM_PARAMETERS WHERE PARAMETER_KEY = 'PROFORMA_DEFAULT_WAREHOUSE_ID';
DELETE FROM dbo.LOG_TRACK_ENTITY_NAMES WHERE ENTITY_NAME = 'SystemParameter';
DELETE FROM dbo.LOG_TRACK_FIELD_NAMES WHERE ENTITY_NAME = '' AND FIELD_NAME IN ('ParameterKey', 'ParameterValue', 'UpdateDate');
GO
