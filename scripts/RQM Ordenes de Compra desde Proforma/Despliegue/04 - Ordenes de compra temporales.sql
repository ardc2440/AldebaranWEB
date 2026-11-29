/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - T9
   Estructuras de la Orden de Compra Temporal, diccionario de referencias, roles y Track
   -------------------------------------------------------------------------------------
   - TEMPORARY_PURCHASE_ORDERS: OC temporal generada desde una proforma. Tiene los mismos datos de
     encabezado de la OC (nulos hasta completarlos en la revisión), el archivo de la proforma (solo el
     nombre; el archivo está en la subcarpeta Proformas de AppSettings:ImageRepositoryPath), el total
     leído de la proforma y el estado: P = Pendiente, A = Aprobada (PURCHASE_ORDER_ID de la OC creada),
     D = Descartada. DIFFERENCE_ACCEPTED: el aprobador acepta la diferencia entre el total de la OC y el
     de la proforma (por ejemplo por redondeo al consolidar referencias).
   - TEMPORARY_PURCHASE_ORDER_DETAILS: líneas leídas (valores originales READ_*) y valores resueltos
     (referencia, bodega, cantidad, costo). LINE_STATUS: I = Identificada, R = Por revisar,
     N = No encontrada, B = Bloqueada, X = Excluida por el usuario (no pasa a la OC). STATUS_NOTE: alerta.
   - PROFORMA_REFERENCE_DICTIONARY: término de la proforma (minúsculas) -> nombre de referencia de
     Aldebaran (color, material o variante). Un término puede tener varios nombres (white -> Blanco, Blanca).
   - Roles: "Cargar proformas" (cargar, revisar, diccionario) y "Aprobar órdenes de compra temporales"
     (aprobar, descartar y modificar OC que provienen de proforma).
   - Nombres de entidades y campos para Consulta de Log > Track.
   Script re-ejecutable. Reversa: Reversa\04 - Reversa ordenes de compra temporales.sql
   ===================================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
IF OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS') IS NULL
    CREATE TABLE dbo.TEMPORARY_PURCHASE_ORDERS
    (
        TEMPORARY_PURCHASE_ORDER_ID         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TEMPORARY_PURCHASE_ORDERS PRIMARY KEY,
        FILE_NAME                           VARCHAR(100)  NOT NULL,
        ORIGINAL_FILE_NAME                  NVARCHAR(255) NOT NULL,
        PROVIDER_ID                         INT           NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDERS_PROVIDER REFERENCES dbo.providers (PROVIDER_ID),
        PROFORMA_NUMBER                     VARCHAR(20)   NULL,
        PROFORMA_DATE                       DATE          NULL,
        REQUEST_DATE                        DATE          NULL,
        EXPECTED_RECEIPT_DATE               DATE          NULL,
        FORWARDER_AGENT_ID                  INT           NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDERS_FORWARDER_AGENT REFERENCES dbo.forwarder_agents (FORWARDER_AGENT_ID),
        SHIPMENT_FORWARDER_AGENT_METHOD_ID  SMALLINT      NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDERS_SHIPMENT_METHOD REFERENCES dbo.shipment_forwarder_agent_methods (SHIPMENT_FORWARDER_AGENT_METHOD_ID),
        IMPORT_NUMBER                       VARCHAR(20)   NULL,
        EMBARKATION_PORT                    VARCHAR(50)   NULL,
        PROFORMA_TOTAL                      DECIMAL(18,4) NULL,
        ADDITIONAL_COST                     DECIMAL(18,4) NOT NULL CONSTRAINT DF_TEMPORARY_PURCHASE_ORDERS_ADDITIONAL_COST DEFAULT (0),
        TOTAL_VALUE                         DECIMAL(18,4) NOT NULL CONSTRAINT DF_TEMPORARY_PURCHASE_ORDERS_TOTAL_VALUE DEFAULT (0),
        DIFFERENCE_ACCEPTED                 BIT           NOT NULL CONSTRAINT DF_TEMPORARY_PURCHASE_ORDERS_DIFFERENCE_ACCEPTED DEFAULT (0),
        STATUS                              CHAR(1)       NOT NULL CONSTRAINT DF_TEMPORARY_PURCHASE_ORDERS_STATUS DEFAULT ('P'),
        PURCHASE_ORDER_ID                   INT           NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDERS_PURCHASE_ORDER REFERENCES dbo.purchase_orders (PURCHASE_ORDER_ID),
        EMPLOYEE_ID                         INT           NOT NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDERS_EMPLOYEE REFERENCES dbo.employees (EMPLOYEE_ID),
        CREATION_DATE                       DATETIME      NOT NULL CONSTRAINT DF_TEMPORARY_PURCHASE_ORDERS_CREATION_DATE DEFAULT (GETDATE()),
        CLOSED_BY_EMPLOYEE_ID               INT           NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDERS_CLOSED_BY REFERENCES dbo.employees (EMPLOYEE_ID),
        CLOSING_DATE                        DATETIME      NULL,
        CLOSING_REASON                      VARCHAR(250)  NULL,
        CONSTRAINT CK_TEMPORARY_PURCHASE_ORDERS_STATUS CHECK (STATUS IN ('P', 'A', 'D')),
        CONSTRAINT CK_TEMPORARY_PURCHASE_ORDERS_APPROVED CHECK (STATUS <> 'A' OR PURCHASE_ORDER_ID IS NOT NULL),
        CONSTRAINT CK_TEMPORARY_PURCHASE_ORDERS_CLOSED CHECK (STATUS = 'P' OR (CLOSED_BY_EMPLOYEE_ID IS NOT NULL AND CLOSING_DATE IS NOT NULL)),
        CONSTRAINT CK_TEMPORARY_PURCHASE_ORDERS_COSTS CHECK (ADDITIONAL_COST >= 0 AND TOTAL_VALUE >= 0 AND (PROFORMA_TOTAL IS NULL OR PROFORMA_TOTAL >= 0))
    );
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_TEMPORARY_PURCHASE_ORDERS_PURCHASE_ORDER' AND object_id = OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS'))
    CREATE UNIQUE INDEX UQ_TEMPORARY_PURCHASE_ORDERS_PURCHASE_ORDER
        ON dbo.TEMPORARY_PURCHASE_ORDERS (PURCHASE_ORDER_ID) WHERE PURCHASE_ORDER_ID IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TEMPORARY_PURCHASE_ORDERS_STATUS' AND object_id = OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS'))
    CREATE INDEX IX_TEMPORARY_PURCHASE_ORDERS_STATUS
        ON dbo.TEMPORARY_PURCHASE_ORDERS (STATUS, CREATION_DATE) INCLUDE (PROVIDER_ID, PROFORMA_NUMBER);
GO
IF OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDER_DETAILS') IS NULL
    CREATE TABLE dbo.TEMPORARY_PURCHASE_ORDER_DETAILS
    (
        TEMPORARY_PURCHASE_ORDER_DETAIL_ID  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TEMPORARY_PURCHASE_ORDER_DETAILS PRIMARY KEY,
        TEMPORARY_PURCHASE_ORDER_ID         INT           NOT NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDER_DETAILS_ORDER REFERENCES dbo.TEMPORARY_PURCHASE_ORDERS (TEMPORARY_PURCHASE_ORDER_ID),
        LINE_NUMBER                         SMALLINT      NOT NULL,
        READ_CODE                           VARCHAR(50)   NULL,
        READ_REFERENCE                      VARCHAR(100)  NULL,
        READ_DESCRIPTION                    NVARCHAR(500) NULL,
        READ_QUANTITY                       DECIMAL(18,4) NULL,
        READ_UNIT_COST                      DECIMAL(18,8) NULL,
        READ_AMOUNT                         DECIMAL(18,4) NULL,
        REFERENCE_ID                        INT           NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDER_DETAILS_REFERENCE REFERENCES dbo.item_references (REFERENCE_ID),
        WAREHOUSE_ID                        SMALLINT      NULL CONSTRAINT FK_TEMPORARY_PURCHASE_ORDER_DETAILS_WAREHOUSE REFERENCES dbo.warehouses (WAREHOUSE_ID),
        REQUESTED_QUANTITY                  INT           NULL,
        UNIT_COST                           DECIMAL(18,8) NULL,
        LINE_STATUS                         CHAR(1)       NOT NULL,
        STATUS_NOTE                         NVARCHAR(500) NULL,
        CONSTRAINT CK_TEMPORARY_PURCHASE_ORDER_DETAILS_STATUS CHECK (LINE_STATUS IN ('I', 'R', 'N', 'B', 'X')),
        CONSTRAINT CK_TEMPORARY_PURCHASE_ORDER_DETAILS_VALUES CHECK ((REQUESTED_QUANTITY IS NULL OR REQUESTED_QUANTITY > 0) AND (UNIT_COST IS NULL OR UNIT_COST >= 0)),
        CONSTRAINT UQ_TEMPORARY_PURCHASE_ORDER_DETAILS_LINE UNIQUE (TEMPORARY_PURCHASE_ORDER_ID, LINE_NUMBER)
    );
GO
-- Ambientes con la versión anterior del script (costos con 4 decimales): se amplían a 8 sin pérdida de datos.
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDER_DETAILS') AND name IN ('UNIT_COST', 'READ_UNIT_COST') AND scale < 8)
BEGIN
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDER_DETAILS DROP CONSTRAINT CK_TEMPORARY_PURCHASE_ORDER_DETAILS_VALUES;
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDER_DETAILS ALTER COLUMN READ_UNIT_COST DECIMAL(18,8) NULL;
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDER_DETAILS ALTER COLUMN UNIT_COST DECIMAL(18,8) NULL;
    ALTER TABLE dbo.TEMPORARY_PURCHASE_ORDER_DETAILS ADD CONSTRAINT CK_TEMPORARY_PURCHASE_ORDER_DETAILS_VALUES
        CHECK ((REQUESTED_QUANTITY IS NULL OR REQUESTED_QUANTITY > 0) AND (UNIT_COST IS NULL OR UNIT_COST >= 0));
END
GO
IF OBJECT_ID('dbo.PROFORMA_REFERENCE_DICTIONARY') IS NULL
    CREATE TABLE dbo.PROFORMA_REFERENCE_DICTIONARY
    (
        PROFORMA_REFERENCE_DICTIONARY_ID    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PROFORMA_REFERENCE_DICTIONARY PRIMARY KEY,
        SOURCE_TERM                         VARCHAR(50)   NOT NULL,
        REFERENCE_NAME                      VARCHAR(50)   NOT NULL,
        IS_ACTIVE                           BIT           NOT NULL CONSTRAINT DF_PROFORMA_REFERENCE_DICTIONARY_IS_ACTIVE DEFAULT (1),
        CREATION_DATE                       DATETIME      NOT NULL CONSTRAINT DF_PROFORMA_REFERENCE_DICTIONARY_CREATION_DATE DEFAULT (GETDATE()),
        CONSTRAINT CK_PROFORMA_REFERENCE_DICTIONARY_TERM CHECK (LEN(LTRIM(RTRIM(SOURCE_TERM))) > 0 AND SOURCE_TERM = LOWER(SOURCE_TERM) COLLATE Latin1_General_CS_AS),
        CONSTRAINT CK_PROFORMA_REFERENCE_DICTIONARY_NAME CHECK (LEN(LTRIM(RTRIM(REFERENCE_NAME))) > 0)
    );
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_PROFORMA_REFERENCE_DICTIONARY_ACTIVE' AND object_id = OBJECT_ID('dbo.PROFORMA_REFERENCE_DICTIONARY'))
    CREATE UNIQUE INDEX UQ_PROFORMA_REFERENCE_DICTIONARY_ACTIVE
        ON dbo.PROFORMA_REFERENCE_DICTIONARY (SOURCE_TERM, REFERENCE_NAME) WHERE IS_ACTIVE = 1;
GO
/* ---------- Roles ---------- */
INSERT INTO dbo.AspNetRoles (Id, ConcurrencyStamp, Name, NormalizedName)
SELECT CAST(NEWID() AS NVARCHAR(450)), CAST(NEWID() AS NVARCHAR(MAX)), r.Name, UPPER(r.Name)
  FROM (VALUES (N'Cargar proformas'), (N'Aprobar órdenes de compra temporales')) r(Name)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles x WHERE x.NormalizedName = UPPER(r.Name));
GO
/* ---------- Nombres para el Track ---------- */
INSERT INTO dbo.LOG_TRACK_ENTITY_NAMES (ENTITY_NAME, DISPLAY_NAME, IS_ACTIVE)
SELECT v.E, v.D, 1
  FROM (VALUES ('TemporaryPurchaseOrder', N'Orden de compra temporal'),
               ('TemporaryPurchaseOrderDetail', N'Detalle de orden de compra temporal'),
               ('ProformaReferenceDictionary', N'Diccionario de referencias de proformas')) v(E, D)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_ENTITY_NAMES x WHERE x.ENTITY_NAME = v.E);
INSERT INTO dbo.LOG_TRACK_FIELD_NAMES (ENTITY_NAME, FIELD_NAME, DISPLAY_NAME, IS_TECHNICAL)
SELECT v.E, v.F, v.D, v.T
  FROM (VALUES ('', 'OriginalFileName', N'Archivo de la proforma', 0),
               ('', 'ProformaDate', N'Fecha de la proforma', 0),
               ('', 'ProformaTotal', N'Total de la proforma', 0),
               ('', 'DifferenceAccepted', N'Diferencia aceptada', 0),
               ('', 'LineStatus', N'Estado de la línea', 0),
               ('', 'StatusNote', N'Alerta de la línea', 0),
               ('', 'SourceTerm', N'Término de la proforma', 0),
               ('', 'ReferenceName', N'Nombre de la referencia', 0),
               ('', 'ClosingReason', N'Motivo de cierre', 0)) v(E, F, D, T)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_FIELD_NAMES x WHERE x.ENTITY_NAME = v.E AND x.FIELD_NAME = v.F);
GO
/* ---------- Verificación ---------- */
SELECT t.name AS Tabla, (SELECT COUNT(*) FROM sys.columns c WHERE c.object_id = t.object_id) AS Columnas
  FROM sys.tables t WHERE t.name IN ('TEMPORARY_PURCHASE_ORDERS', 'TEMPORARY_PURCHASE_ORDER_DETAILS', 'PROFORMA_REFERENCE_DICTIONARY');
SELECT Name FROM dbo.AspNetRoles WHERE NormalizedName IN (UPPER(N'Cargar proformas'), UPPER(N'Aprobar órdenes de compra temporales'));
GO
