/* =====================================================================================
   RQM Alerta de OC en Tránsito por Pedidos Anulados - A7 y A8
   - notification_templates: TransitOrderAlert:Created (correo a los funcionarios asignados; el detalle, con la acción
     de cada pedido, lo arma la aplicación).
   - notification_definitions: una notificación de escritorio por acción (cancelación, cierre con pendiente y
     disminución) para los usuarios con el rol de consulta, cuando hay alertas de esa acción en los últimos 2 minutos
     (validación cada 2 minutos: un aviso por alerta). El título de la notificación indica la acción.
   Requiere el script 11. Re-ejecutable. Reversa: Reversa\13 - Reversa notificaciones de alerta de OC en transito.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO
DECLARE @mensaje nvarchar(max) = N'<p>Hola,</p><p>Se registraron cancelaciones, cierres con pendiente o disminuciones de pedidos cuyas referencias tienen órdenes de compra en tránsito que llegan antes de la entrega pactada. En cada pedido se indica la acción realizada. Revise si conviene solicitar al proveedor la cancelación o reducción de la orden.</p>';
IF NOT EXISTS (SELECT 1 FROM dbo.notification_templates WHERE NAME = 'TransitOrderAlert:Created')
    INSERT INTO dbo.notification_templates (NAME, SUBJECT, MESSAGE)
    VALUES ('TransitOrderAlert:Created', N'ALERTA: ÓRDENES DE COMPRA EN TRÁNSITO AFECTADAS POR PEDIDOS ANULADOS', @mensaje);
ELSE
    UPDATE dbo.notification_templates SET MESSAGE = @mensaje WHERE NAME = 'TransitOrderAlert:Created' AND CAST(MESSAGE AS nvarchar(max)) <> @mensaje;
GO
-- Versión anterior (una sola notificación para las tres acciones), por si se ejecutó en el ambiente de pruebas.
DELETE x FROM dbo.notification_definition_roles x JOIN dbo.notification_definitions d ON d.NOTIFICATION_DEFINITION_ID = x.NOTIFICATION_DEFINITION_ID
 WHERE d.NAME = N'OC en tránsito afectadas por pedidos anulados';
DELETE FROM dbo.notification_definitions WHERE NAME = N'OC en tránsito afectadas por pedidos anulados';
GO
DECLARE @def TABLE (NAME nvarchar(100), TIPO char(1), DESCRIPCION nvarchar(200), MENSAJE nvarchar(300));
INSERT INTO @def VALUES
 (N'OC en tránsito afectadas por pedidos cancelados', 'C', N'Pedidos cancelados con referencias en órdenes de compra en tránsito',
  N'Se cancelaron pedidos con referencias en órdenes de compra en tránsito. Revise el Tablero de notificaciones.'),
 (N'OC en tránsito afectadas por pedidos cerrados con pendiente', 'X', N'Pedidos cerrados con pendiente con referencias en órdenes de compra en tránsito',
  N'Se cerraron con pendiente pedidos con referencias en órdenes de compra en tránsito. Revise el Tablero de notificaciones.'),
 (N'OC en tránsito afectadas por pedidos disminuidos', 'D', N'Pedidos disminuidos con referencias en órdenes de compra en tránsito',
  N'Se disminuyeron pedidos con referencias en órdenes de compra en tránsito. Revise el Tablero de notificaciones.');
INSERT INTO dbo.notification_definitions (NAME, DESCRIPTION, VALIDATION_INTERVAL_MINUTES, VALIDATION_QUERY, QUERY_PARAMETERS, NOTIFICATION_MESSAGE, IS_ACTIVE)
SELECT d.NAME, d.DESCRIPCION, 2,
       N'SELECT COUNT(1) FROM dbo.TRANSIT_ORDER_ALERTS WHERE ANNULMENT_TYPE = ''' + d.TIPO + N''' AND ALERT_DATE >= DATEADD(MINUTE, -2, GETDATE())',
       NULL, d.MENSAJE, 1
  FROM @def d
 WHERE NOT EXISTS (SELECT 1 FROM dbo.notification_definitions x WHERE x.NAME = d.NAME);
INSERT INTO dbo.notification_definition_roles (NOTIFICATION_DEFINITION_ID, ROLE_ID)
SELECT n.NOTIFICATION_DEFINITION_ID, r.Id
  FROM dbo.notification_definitions n
  JOIN @def d ON d.NAME = n.NAME
  JOIN dbo.AspNetRoles r ON r.NormalizedName = UPPER(N'Consulta de notificaciones por OC en tránsito afectadas por pedidos anulados')
 WHERE NOT EXISTS (SELECT 1 FROM dbo.notification_definition_roles x WHERE x.NOTIFICATION_DEFINITION_ID = n.NOTIFICATION_DEFINITION_ID AND x.ROLE_ID = r.Id);
GO
SELECT NAME, NOTIFICATION_MESSAGE FROM dbo.notification_definitions WHERE NAME LIKE N'OC en tránsito afectadas por pedidos %';
GO
