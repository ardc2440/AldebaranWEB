/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - T14
   Completa las OC temporales con lo definido en T13:
   - TEMPORARY_PURCHASE_ORDERS: READ_PROVIDER_ID, READ_PROFORMA_NUMBER, READ_PROFORMA_DATE = valores tal como se
     leyeron de la proforma (lo que el usuario cambie se compara contra estos).
   - TEMPORARY_PURCHASE_ORDER_DETAILS: SOURCE_LINES (líneas de la proforma que forman la línea, varias si se
     consolidó) e IS_ADDED_BY_USER (línea agregada a mano).
   - Proforma única: índice único (proveedor, número) sin contar las descartadas (STATUS = 'D').
   - Nombres en el Track de los campos nuevos.
   Re-ejecutable. Reversa: Reversa\07 - Reversa datos leidos y proforma unica.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDERS', 'READ_PROVIDER_ID') IS NULL
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDERS ADD READ_PROVIDER_ID INT NULL
        CONSTRAINT FK_TEMPORARY_PURCHASE_ORDERS_READ_PROVIDER REFERENCES dbo.providers (PROVIDER_ID);
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDERS', 'READ_PROFORMA_NUMBER') IS NULL
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDERS ADD READ_PROFORMA_NUMBER VARCHAR(20) NULL;
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDERS', 'READ_PROFORMA_DATE') IS NULL
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDERS ADD READ_PROFORMA_DATE DATE NULL;
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDER_DETAILS', 'SOURCE_LINES') IS NULL
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDER_DETAILS ADD SOURCE_LINES VARCHAR(100) NULL;
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDER_DETAILS', 'IS_ADDED_BY_USER') IS NULL
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDER_DETAILS ADD IS_ADDED_BY_USER BIT NOT NULL
        CONSTRAINT DF_TEMPORARY_PURCHASE_ORDER_DETAILS_IS_ADDED_BY_USER DEFAULT (0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_TEMPORARY_PURCHASE_ORDERS_PROFORMA' AND object_id = OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS'))
    CREATE UNIQUE INDEX UQ_TEMPORARY_PURCHASE_ORDERS_PROFORMA
        ON dbo.TEMPORARY_PURCHASE_ORDERS (PROVIDER_ID, PROFORMA_NUMBER)
        WHERE PROVIDER_ID IS NOT NULL AND PROFORMA_NUMBER IS NOT NULL AND STATUS <> 'D';
GO
INSERT INTO dbo.LOG_TRACK_FIELD_NAMES (ENTITY_NAME, FIELD_NAME, DISPLAY_NAME, IS_TECHNICAL)
SELECT v.E, v.F, v.D, v.T
  FROM (VALUES ('', 'ReadProviderId', N'Proveedor leído', 0),
               ('', 'ReadProformaNumber', N'Número de proforma leído', 0),
               ('', 'ReadProformaDate', N'Fecha de proforma leída', 0),
               ('', 'SourceLines', N'Líneas de la proforma', 0),
               ('', 'IsAddedByUser', N'Agregada por el usuario', 0)) v(E, F, D, T)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_FIELD_NAMES x WHERE x.ENTITY_NAME = v.E AND x.FIELD_NAME = v.F);
GO
SELECT c.name FROM sys.columns c WHERE c.object_id IN (OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS'), OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDER_DETAILS'))
   AND c.name IN ('READ_PROVIDER_ID', 'READ_PROFORMA_NUMBER', 'READ_PROFORMA_DATE', 'SOURCE_LINES', 'IS_ADDED_BY_USER');
