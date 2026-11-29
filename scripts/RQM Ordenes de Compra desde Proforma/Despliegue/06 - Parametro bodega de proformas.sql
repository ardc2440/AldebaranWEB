/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - T9
   SYSTEM_PARAMETERS.PROFORMA_DEFAULT_WAREHOUSE_ID: bodega por defecto de las líneas de las órdenes de
   compra temporales (por defecto 2 = Zona Franca). Se modifica en Administración > Proformas > Parámetros.
   Solo inserta si no existe (no sobrescribe el valor que haya definido PROMOS).
   Reversa: Reversa\06 - Reversa parametro bodega de proformas.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.SYSTEM_PARAMETERS WHERE PARAMETER_KEY = 'PROFORMA_DEFAULT_WAREHOUSE_ID')
    INSERT INTO dbo.SYSTEM_PARAMETERS (PARAMETER_KEY, PARAMETER_VALUE, DESCRIPTION, UPDATE_DATE)
    SELECT 'PROFORMA_DEFAULT_WAREHOUSE_ID', CAST(w.WAREHOUSE_ID AS NVARCHAR(10)),
           N'Bodega por defecto (WAREHOUSE_ID) de las líneas de las órdenes de compra temporales creadas desde proformas.', GETDATE()
      FROM dbo.warehouses w WHERE w.WAREHOUSE_NAME = 'Zona Franca';
IF NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_ENTITY_NAMES WHERE ENTITY_NAME = 'SystemParameter')
    INSERT INTO dbo.LOG_TRACK_ENTITY_NAMES (ENTITY_NAME, DISPLAY_NAME, IS_ACTIVE) VALUES ('SystemParameter', N'Parámetro del sistema', 1);
INSERT INTO dbo.LOG_TRACK_FIELD_NAMES (ENTITY_NAME, FIELD_NAME, DISPLAY_NAME, IS_TECHNICAL)
SELECT v.E, v.F, v.D, v.T FROM (VALUES ('', 'ParameterKey', N'Parámetro', 0), ('', 'ParameterValue', N'Valor', 0), ('', 'UpdateDate', N'Fecha de actualización', 1)) v(E, F, D, T)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_FIELD_NAMES x WHERE x.ENTITY_NAME = v.E AND x.FIELD_NAME = v.F);
SELECT PARAMETER_KEY, PARAMETER_VALUE FROM dbo.SYSTEM_PARAMETERS WHERE PARAMETER_KEY = 'PROFORMA_DEFAULT_WAREHOUSE_ID';
GO
