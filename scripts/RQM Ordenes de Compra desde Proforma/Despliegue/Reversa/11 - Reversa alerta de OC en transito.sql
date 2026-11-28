/* Reversa de 11 - Alerta de OC en transito.sql: elimina las alertas, el tipo de alarma (y sus asignaciones), el rol y los nombres del Track. */
SET NOCOUNT ON;
GO
DELETE u FROM dbo.users_alarm_type u JOIN dbo.alarm_types a ON a.ALARM_TYPE_ID = u.ALARM_TYPE_ID WHERE a.NAME = 'OC en tránsito por anulación';
DELETE FROM dbo.alarm_types WHERE NAME = 'OC en tránsito por anulación';
DELETE ur FROM dbo.AspNetUserRoles ur JOIN dbo.AspNetRoles r ON r.Id = ur.RoleId WHERE r.NormalizedName = UPPER(N'Consulta de notificaciones por OC en tránsito afectadas por pedidos anulados');
DELETE FROM dbo.AspNetRoles WHERE NormalizedName = UPPER(N'Consulta de notificaciones por OC en tránsito afectadas por pedidos anulados');
DELETE FROM dbo.LOG_TRACK_ENTITY_NAMES WHERE ENTITY_NAME IN ('TransitOrderAlert', 'VisualizedTransitOrderAlert');
DELETE FROM dbo.LOG_TRACK_FIELD_NAMES WHERE ENTITY_NAME = '' AND FIELD_NAME IN ('AnnulmentType', 'AlertDate', 'EmailSentDate', 'ReleasedQuantity', 'ResultingAvailable', 'TransitQuantity', 'VisualizedDate');
GO
IF OBJECT_ID('dbo.VISUALIZED_TRANSIT_ORDER_ALERTS') IS NOT NULL DROP TABLE dbo.VISUALIZED_TRANSIT_ORDER_ALERTS;
IF OBJECT_ID('dbo.TRANSIT_ORDER_ALERT_PURCHASE_ORDERS') IS NOT NULL DROP TABLE dbo.TRANSIT_ORDER_ALERT_PURCHASE_ORDERS;
IF OBJECT_ID('dbo.TRANSIT_ORDER_ALERT_DETAILS') IS NOT NULL DROP TABLE dbo.TRANSIT_ORDER_ALERT_DETAILS;
IF OBJECT_ID('dbo.TRANSIT_ORDER_ALERTS') IS NOT NULL DROP TABLE dbo.TRANSIT_ORDER_ALERTS;
GO
