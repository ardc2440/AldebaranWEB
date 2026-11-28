/* =====================================================================================
   RQM Alerta de OC en Tránsito por Pedidos Anulados - A1
   Estructuras de la alerta, tipo de alarma, rol de consulta y nombres para el Track.
   -------------------------------------------------------------------------------------
   - TRANSIT_ORDER_ALERTS: pedido anulado que tenía referencias con OC en tránsito (estado Pendiente).
     ANNULMENT_TYPE: C = cancelación, X = cierre con cantidades pendientes, D = disminución de cantidades.
   - TRANSIT_ORDER_ALERT_DETAILS: por referencia, cantidad liberada y disponible resultante.
   - TRANSIT_ORDER_ALERT_PURCHASE_ORDERS: foto de cada OC en tránsito de la referencia al momento de la alerta.
   - VISUALIZED_TRANSIT_ORDER_ALERTS: quién ocultó (vio) la alerta en el Tablero y cuándo.
   - EMAIL_SENT_DATE: cuándo se envió el correo a los funcionarios asignados (NULL = pendiente).
   - alarm_types: "OC en tránsito por anulación" (se asigna en Alarmas por funcionario).
   - Rol: "Consulta de notificaciones por OC en tránsito afectadas por pedidos anulados".
   Re-ejecutable. Reversa: Reversa\11 - Reversa alerta de OC en transito.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO
IF OBJECT_ID('dbo.TRANSIT_ORDER_ALERTS') IS NULL
    CREATE TABLE dbo.TRANSIT_ORDER_ALERTS (
        TRANSIT_ORDER_ALERT_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TRANSIT_ORDER_ALERTS PRIMARY KEY,
        CUSTOMER_ORDER_ID INT NOT NULL CONSTRAINT FK_TRANSIT_ORDER_ALERTS_ORDER REFERENCES dbo.customer_orders (CUSTOMER_ORDER_ID),
        ANNULMENT_TYPE CHAR(1) NOT NULL CONSTRAINT CK_TRANSIT_ORDER_ALERTS_TYPE CHECK (ANNULMENT_TYPE IN ('C', 'X', 'D')),
        ALERT_DATE DATETIME NOT NULL CONSTRAINT DF_TRANSIT_ORDER_ALERTS_DATE DEFAULT (GETDATE()),
        EMPLOYEE_ID INT NULL CONSTRAINT FK_TRANSIT_ORDER_ALERTS_EMPLOYEE REFERENCES dbo.employees (EMPLOYEE_ID),
        EMAIL_SENT_DATE DATETIME NULL);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TRANSIT_ORDER_ALERTS_DATE')
    CREATE INDEX IX_TRANSIT_ORDER_ALERTS_DATE ON dbo.TRANSIT_ORDER_ALERTS (ALERT_DATE DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TRANSIT_ORDER_ALERTS_EMAIL')
    CREATE INDEX IX_TRANSIT_ORDER_ALERTS_EMAIL ON dbo.TRANSIT_ORDER_ALERTS (TRANSIT_ORDER_ALERT_ID) WHERE EMAIL_SENT_DATE IS NULL;
GO
IF OBJECT_ID('dbo.TRANSIT_ORDER_ALERT_DETAILS') IS NULL
    CREATE TABLE dbo.TRANSIT_ORDER_ALERT_DETAILS (
        TRANSIT_ORDER_ALERT_DETAIL_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TRANSIT_ORDER_ALERT_DETAILS PRIMARY KEY,
        TRANSIT_ORDER_ALERT_ID INT NOT NULL CONSTRAINT FK_TRANSIT_ORDER_ALERT_DETAILS_ALERT REFERENCES dbo.TRANSIT_ORDER_ALERTS (TRANSIT_ORDER_ALERT_ID) ON DELETE CASCADE,
        REFERENCE_ID INT NOT NULL CONSTRAINT FK_TRANSIT_ORDER_ALERT_DETAILS_REFERENCE REFERENCES dbo.item_references (REFERENCE_ID),
        RELEASED_QUANTITY INT NOT NULL,
        RESULTING_AVAILABLE INT NOT NULL);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TRANSIT_ORDER_ALERT_DETAILS_ALERT')
    CREATE INDEX IX_TRANSIT_ORDER_ALERT_DETAILS_ALERT ON dbo.TRANSIT_ORDER_ALERT_DETAILS (TRANSIT_ORDER_ALERT_ID);
GO
IF OBJECT_ID('dbo.TRANSIT_ORDER_ALERT_PURCHASE_ORDERS') IS NULL
    CREATE TABLE dbo.TRANSIT_ORDER_ALERT_PURCHASE_ORDERS (
        TRANSIT_ORDER_ALERT_PURCHASE_ORDER_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TRANSIT_ORDER_ALERT_PURCHASE_ORDERS PRIMARY KEY,
        TRANSIT_ORDER_ALERT_DETAIL_ID INT NOT NULL CONSTRAINT FK_TRANSIT_ORDER_ALERT_PO_DETAIL REFERENCES dbo.TRANSIT_ORDER_ALERT_DETAILS (TRANSIT_ORDER_ALERT_DETAIL_ID) ON DELETE CASCADE,
        PURCHASE_ORDER_ID INT NOT NULL CONSTRAINT FK_TRANSIT_ORDER_ALERT_PO_ORDER REFERENCES dbo.purchase_orders (PURCHASE_ORDER_ID),
        REQUEST_DATE DATE NOT NULL,
        EXPECTED_RECEIPT_DATE DATE NOT NULL,
        TRANSIT_QUANTITY INT NOT NULL);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TRANSIT_ORDER_ALERT_PO_DETAIL')
    CREATE INDEX IX_TRANSIT_ORDER_ALERT_PO_DETAIL ON dbo.TRANSIT_ORDER_ALERT_PURCHASE_ORDERS (TRANSIT_ORDER_ALERT_DETAIL_ID);
GO
IF OBJECT_ID('dbo.VISUALIZED_TRANSIT_ORDER_ALERTS') IS NULL
    CREATE TABLE dbo.VISUALIZED_TRANSIT_ORDER_ALERTS (
        TRANSIT_ORDER_ALERT_ID INT NOT NULL CONSTRAINT FK_VISUALIZED_TRANSIT_ORDER_ALERTS_ALERT REFERENCES dbo.TRANSIT_ORDER_ALERTS (TRANSIT_ORDER_ALERT_ID) ON DELETE CASCADE,
        EMPLOYEE_ID INT NOT NULL CONSTRAINT FK_VISUALIZED_TRANSIT_ORDER_ALERTS_EMPLOYEE REFERENCES dbo.employees (EMPLOYEE_ID),
        VISUALIZED_DATE DATETIME NOT NULL CONSTRAINT DF_VISUALIZED_TRANSIT_ORDER_ALERTS_DATE DEFAULT (GETDATE()),
        CONSTRAINT PK_VISUALIZED_TRANSIT_ORDER_ALERTS PRIMARY KEY (TRANSIT_ORDER_ALERT_ID, EMPLOYEE_ID));
GO
IF NOT EXISTS (SELECT 1 FROM dbo.alarm_types WHERE NAME = 'OC en tránsito por anulación')
    INSERT INTO dbo.alarm_types (DOCUMENT_TYPE_ID, NAME, DESCRIPTION)
    SELECT DOCUMENT_TYPE_ID, 'OC en tránsito por anulación', 'Alarmas de órdenes de compra en tránsito afectadas por pedidos cancelados, cerrados o disminuidos'
      FROM dbo.document_types WHERE DOCUMENT_TYPE_CODE = 'P';
GO
INSERT INTO dbo.AspNetRoles (Id, ConcurrencyStamp, Name, NormalizedName)
SELECT CAST(NEWID() AS NVARCHAR(450)), CAST(NEWID() AS NVARCHAR(MAX)), r.Name, UPPER(r.Name)
  FROM (VALUES (N'Consulta de notificaciones por OC en tránsito afectadas por pedidos anulados')) r(Name)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles x WHERE x.NormalizedName = UPPER(r.Name));
GO
INSERT INTO dbo.LOG_TRACK_ENTITY_NAMES (ENTITY_NAME, DISPLAY_NAME, IS_ACTIVE)
SELECT v.E, v.D, 1 FROM (VALUES ('TransitOrderAlert', N'Alerta de OC en tránsito por pedido anulado'),
                                ('VisualizedTransitOrderAlert', N'Visualización de alerta de OC en tránsito')) v(E, D)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_ENTITY_NAMES x WHERE x.ENTITY_NAME = v.E);
INSERT INTO dbo.LOG_TRACK_FIELD_NAMES (ENTITY_NAME, FIELD_NAME, DISPLAY_NAME, IS_TECHNICAL)
SELECT v.E, v.F, v.D, v.T
  FROM (VALUES ('', 'AnnulmentType', N'Tipo de anulación', 0),
               ('', 'AlertDate', N'Fecha de la alerta', 0),
               ('', 'EmailSentDate', N'Fecha de envío del correo', 0),
               ('', 'ReleasedQuantity', N'Cantidad liberada', 0),
               ('', 'ResultingAvailable', N'Disponible resultante', 0),
               ('', 'TransitQuantity', N'Cantidad en tránsito', 0),
               ('', 'VisualizedDate', N'Fecha de visualización', 0)) v(E, F, D, T)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.LOG_TRACK_FIELD_NAMES x WHERE x.ENTITY_NAME = v.E AND x.FIELD_NAME = v.F);
GO
SELECT ALARM_TYPE_ID, NAME FROM dbo.alarm_types WHERE NAME = 'OC en tránsito por anulación';
