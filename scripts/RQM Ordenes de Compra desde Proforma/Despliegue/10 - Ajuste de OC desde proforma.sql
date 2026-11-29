/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - Control de cambios 001 (T20)
   Ajuste de una OC en tránsito desde una proforma modificada (mismo proveedor y número):
   - TEMPORARY_PURCHASE_ORDERS.ADJUSTS_PURCHASE_ORDER_ID: la OC temporal es una nueva versión de la proforma que
     ajusta esa OC (NULL = carga inicial). VERSION_NUMBER: 1 = carga inicial; 2, 3... = ajustes.
   - Proforma única: un solo cargue pendiente por proveedor + número (índice filtrado a STATUS = 'P'); las versiones
     aprobadas o descartadas quedan como historia.
   - TEMPORARY_PURCHASE_ORDER_VARIATIONS: variaciones aplicadas a la OC al aprobar el ajuste (trazabilidad):
     A = referencia agregada, R = retirada, Q = cantidad, C = costo unitario, X = costos adicionales.
   - TEMPORARY_PURCHASE_ORDERS.MODIFIED_PURCHASE_ORDER_ID: modificación de la OC (modified_purchase_orders) que generó
     el ajuste aprobado. Distingue en el log de modificaciones de OC las hechas desde una proforma de las manuales.
   Estados de la OC que admiten ajuste: Pendiente (STATUS_ORDER 1). Confirmada, Cancelada o con un ajuste en
   aprobación no admiten (la carga se rechaza indicando el motivo).
   Re-ejecutable. Reversa: Reversa\10 - Reversa ajuste de OC desde proforma.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDERS', 'ADJUSTS_PURCHASE_ORDER_ID') IS NULL
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDERS ADD ADJUSTS_PURCHASE_ORDER_ID INT NULL
        CONSTRAINT FK_TEMPORARY_PURCHASE_ORDERS_ADJUSTS REFERENCES dbo.purchase_orders (PURCHASE_ORDER_ID);
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDERS', 'VERSION_NUMBER') IS NULL
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDERS ADD VERSION_NUMBER SMALLINT NOT NULL
        CONSTRAINT DF_TEMPORARY_PURCHASE_ORDERS_VERSION_NUMBER DEFAULT (1);
IF COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDERS', 'MODIFIED_PURCHASE_ORDER_ID') IS NULL
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDERS ADD MODIFIED_PURCHASE_ORDER_ID INT NULL
        CONSTRAINT FK_TEMPORARY_PURCHASE_ORDERS_MODIFIED REFERENCES dbo.modified_purchase_orders (MODIFIED_PURCHASE_ORDER_ID);
GO
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_TEMPORARY_PURCHASE_ORDERS_PROFORMA' AND object_id = OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS')
           AND filter_definition NOT LIKE '%''P''%')
    DROP INDEX UQ_TEMPORARY_PURCHASE_ORDERS_PROFORMA ON dbo.TEMPORARY_PURCHASE_ORDERS;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_TEMPORARY_PURCHASE_ORDERS_PROFORMA' AND object_id = OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS'))
    CREATE UNIQUE INDEX UQ_TEMPORARY_PURCHASE_ORDERS_PROFORMA
        ON dbo.TEMPORARY_PURCHASE_ORDERS (PROVIDER_ID, PROFORMA_NUMBER)
        WHERE PROVIDER_ID IS NOT NULL AND PROFORMA_NUMBER IS NOT NULL AND STATUS = 'P';
-- La OC creada desde una proforma tiene una sola carga inicial; las versiones de ajuste aprobadas también la referencian.
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_TEMPORARY_PURCHASE_ORDERS_PURCHASE_ORDER' AND object_id = OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS')
           AND filter_definition NOT LIKE '%ADJUSTS%')
    DROP INDEX UQ_TEMPORARY_PURCHASE_ORDERS_PURCHASE_ORDER ON dbo.TEMPORARY_PURCHASE_ORDERS;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_TEMPORARY_PURCHASE_ORDERS_PURCHASE_ORDER' AND object_id = OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS'))
    CREATE UNIQUE INDEX UQ_TEMPORARY_PURCHASE_ORDERS_PURCHASE_ORDER ON dbo.TEMPORARY_PURCHASE_ORDERS (PURCHASE_ORDER_ID)
        WHERE PURCHASE_ORDER_ID IS NOT NULL AND ADJUSTS_PURCHASE_ORDER_ID IS NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TEMPORARY_PURCHASE_ORDERS_ADJUSTS' AND object_id = OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS'))
    CREATE INDEX IX_TEMPORARY_PURCHASE_ORDERS_ADJUSTS ON dbo.TEMPORARY_PURCHASE_ORDERS (ADJUSTS_PURCHASE_ORDER_ID) WHERE ADJUSTS_PURCHASE_ORDER_ID IS NOT NULL;
GO
IF OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDER_VARIATIONS') IS NULL
    CREATE TABLE dbo.TEMPORARY_PURCHASE_ORDER_VARIATIONS
    (
        TEMPORARY_PURCHASE_ORDER_VARIATION_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TEMPORARY_PURCHASE_ORDER_VARIATIONS PRIMARY KEY,
        TEMPORARY_PURCHASE_ORDER_ID INT NOT NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDER_VARIATIONS_ORDER REFERENCES dbo.TEMPORARY_PURCHASE_ORDERS (TEMPORARY_PURCHASE_ORDER_ID),
        VARIATION_TYPE CHAR(1) NOT NULL,
        REFERENCE_ID INT NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDER_VARIATIONS_REFERENCE REFERENCES dbo.item_references (REFERENCE_ID),
        PREVIOUS_QUANTITY INT NULL,
        NEW_QUANTITY INT NULL,
        PREVIOUS_VALUE DECIMAL(18,8) NULL,
        NEW_VALUE DECIMAL(18,8) NULL,
        CONSTRAINT CK_TEMPORARY_PURCHASE_ORDER_VARIATIONS_TYPE CHECK (VARIATION_TYPE IN ('A', 'R', 'Q', 'C', 'X'))
    );
GO
IF NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_ENTITY_NAMES WHERE ENTITY_NAME = 'TemporaryPurchaseOrderVariation')
    INSERT INTO dbo.LOG_TRACK_ENTITY_NAMES (ENTITY_NAME, DISPLAY_NAME, IS_ACTIVE) VALUES ('TemporaryPurchaseOrderVariation', N'Variación de ajuste de OC desde proforma', 1);
INSERT INTO dbo.LOG_TRACK_FIELD_NAMES (ENTITY_NAME, FIELD_NAME, DISPLAY_NAME, IS_TECHNICAL)
SELECT v.E, v.F, v.D, v.T
  FROM (VALUES ('', 'AdjustsPurchaseOrderId', N'Ajusta la orden de compra', 0),
               ('', 'VersionNumber', N'Versión de la proforma', 0),
               ('', 'VariationType', N'Tipo de variación', 0),
               ('', 'PreviousQuantity', N'Cantidad anterior', 0),
               ('', 'NewQuantity', N'Cantidad nueva', 0),
               ('', 'PreviousValue', N'Valor anterior', 0),
               ('', 'NewValue', N'Valor nuevo', 0),
               ('', 'ModifiedPurchaseOrderId', N'Modificación de la OC aplicada', 0)) v(E, F, D, T)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_FIELD_NAMES x WHERE x.ENTITY_NAME = v.E AND x.FIELD_NAME = v.F);
GO
SELECT COL_LENGTH('dbo.TEMPORARY_PURCHASE_ORDERS', 'ADJUSTS_PURCHASE_ORDER_ID') AS ADJUSTS, OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDER_VARIATIONS') AS VARIATIONS;
