/* RQM Órdenes de Compra desde Proforma - Reversa T2. Re-ejecutable. */
SET NOCOUNT ON;
GO
DELETE FROM dbo.LOG_TRACK_FIELD_NAMES WHERE ENTITY_NAME = '' AND FIELD_NAME IN ('UnitCost', 'TotalValue', 'AdditionalCost');
GO
