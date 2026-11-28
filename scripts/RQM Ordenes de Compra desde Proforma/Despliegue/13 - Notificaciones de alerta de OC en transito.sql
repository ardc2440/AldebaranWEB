/* =====================================================================================
   RQM Alerta de OC en Tránsito por Pedidos Anulados - A7 y A8
   - notification_templates: TransitOrderAlert:Created (correo a los funcionarios asignados; el detalle lo arma la aplicación).
   - notification_definitions: notificación de escritorio "OC en tránsito afectadas por pedidos anulados" para los usuarios con
     el rol de consulta, cuando hay alertas de los últimos 2 minutos (validación cada 2 minutos: un aviso por alerta).
   Requiere el script 11. Re-ejecutable. Reversa: Reversa\13 - Reversa notificaciones de alerta de OC en transito.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.notification_templates WHERE NAME = 'TransitOrderAlert:Created')
    INSERT INTO dbo.notification_templates (NAME, SUBJECT, MESSAGE)
    VALUES ('TransitOrderAlert:Created', N'ALERTA: ÓRDENES DE COMPRA EN TRÁNSITO AFECTADAS POR PEDIDOS ANULADOS',
            N'<p>Hola,</p><p>Se anularon (cancelación, cierre o disminución) pedidos cuyas referencias tienen órdenes de compra en tránsito que llegan antes de la entrega pactada. Revise si conviene solicitar al proveedor la cancelación o reducción de la orden.</p>');
GO
IF NOT EXISTS (SELECT 1 FROM dbo.notification_definitions WHERE NAME = N'OC en tránsito afectadas por pedidos anulados')
    INSERT INTO dbo.notification_definitions (NAME, DESCRIPTION, VALIDATION_INTERVAL_MINUTES, VALIDATION_QUERY, QUERY_PARAMETERS, NOTIFICATION_MESSAGE, IS_ACTIVE)
    VALUES (N'OC en tránsito afectadas por pedidos anulados',
            N'Pedidos cancelados, cerrados o disminuidos con referencias en órdenes de compra en tránsito',
            2,
            N'SELECT COUNT(1) FROM dbo.TRANSIT_ORDER_ALERTS WHERE ALERT_DATE >= DATEADD(MINUTE, -2, GETDATE())',
            NULL,
            N'Se anularon pedidos con órdenes de compra en tránsito. Revise el Tablero de notificaciones.',
            1);
INSERT INTO dbo.notification_definition_roles (NOTIFICATION_DEFINITION_ID, ROLE_ID)
SELECT d.NOTIFICATION_DEFINITION_ID, r.Id
  FROM dbo.notification_definitions d
  JOIN dbo.AspNetRoles r ON r.NormalizedName IN (UPPER(N'Consulta de notificaciones por OC en tránsito afectadas por pedidos anulados'))
 WHERE d.NAME = N'OC en tránsito afectadas por pedidos anulados'
   AND NOT EXISTS (SELECT 1 FROM dbo.notification_definition_roles x WHERE x.NOTIFICATION_DEFINITION_ID = d.NOTIFICATION_DEFINITION_ID AND x.ROLE_ID = r.Id);
GO
