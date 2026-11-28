/* Reversa de 13 - Notificaciones de alerta de OC en transito.sql */
SET NOCOUNT ON;
GO
DELETE x FROM dbo.notification_definition_roles x JOIN dbo.notification_definitions d ON d.NOTIFICATION_DEFINITION_ID = x.NOTIFICATION_DEFINITION_ID
 WHERE d.NAME = N'OC en tránsito afectadas por pedidos anulados';
DELETE FROM dbo.notification_definitions WHERE NAME = N'OC en tránsito afectadas por pedidos anulados';
DELETE FROM dbo.notification_templates WHERE NAME = 'TransitOrderAlert:Created';
GO
