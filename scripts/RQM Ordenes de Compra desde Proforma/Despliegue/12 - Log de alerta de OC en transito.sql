/* =====================================================================================
   RQM Alerta de OC en Tránsito por Pedidos Anulados - A6
   Consulta de Log > Log de inventarios > Visualización de alarmas: tipo "OC en tránsito afectadas por pedidos anulados".
   - ALARM_VISUALIZATION_LOG_TYPES: TRANSIT_ORDER_ALERT (contexto I, rol Log de inventarios).
   - VW_ALARM_LOG y VW_ALARM_LOG_VISUALIZATIONS: se agrega el bloque de la alerta (marcado para la reversa) a la
     definición vigente de cada vista, sin reescribir los demás tipos.
   Requiere: RQM Complemento Consulta de Logs (script 03) y el script 11.
   Re-ejecutable. Reversa: Reversa\12 - Reversa log de alerta de OC en transito.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO
MERGE dbo.ALARM_VISUALIZATION_LOG_TYPES AS t
USING (VALUES ('TRANSIT_ORDER_ALERT', N'OC en tránsito afectadas por pedidos anulados', 'I', N'Log de inventarios', 5)) AS s (CODE, NAME, CONTEXT, ROLE_NAME, DISPLAY_ORDER)
ON t.CODE = s.CODE
WHEN MATCHED THEN UPDATE SET NAME = s.NAME, CONTEXT = s.CONTEXT, ROLE_NAME = s.ROLE_NAME, DISPLAY_ORDER = s.DISPLAY_ORDER
WHEN NOT MATCHED THEN INSERT (CODE, NAME, CONTEXT, ROLE_NAME, DISPLAY_ORDER) VALUES (s.CODE, s.NAME, s.CONTEXT, s.ROLE_NAME, s.DISPLAY_ORDER);
GO
DECLARE @d NVARCHAR(MAX) = OBJECT_DEFINITION(OBJECT_ID('dbo.VW_ALARM_LOG'));
IF CHARINDEX('/*TRANSIT_ORDER_ALERT_BEGIN*/', @d) = 0
BEGIN
    SET @d = STUFF(@d, CHARINDEX('CREATE', @d), 6, 'ALTER');
    WHILE RIGHT(@d, 1) IN (CHAR(13), CHAR(10), CHAR(9), ' ', ';') SET @d = LEFT(@d, LEN(@d + 'x') - 2);
    SET @d = @d + N'
    /*TRANSIT_ORDER_ALERT_BEGIN*/ UNION ALL
    SELECT ''TRANSIT_ORDER_ALERT'', CAST(a.TRANSIT_ORDER_ALERT_ID AS VARCHAR(50)), a.ALERT_DATE,
           CONCAT(N''Pedido '', o.ORDER_NUMBER, N'' - '', c.CUSTOMER_NAME),
           CONCAT(CASE a.ANNULMENT_TYPE WHEN ''C'' THEN N''Cancelación'' WHEN ''X'' THEN N''Cierre con pendiente'' ELSE N''Disminución'' END,
                  N'' · '', (SELECT COUNT(*) FROM dbo.TRANSIT_ORDER_ALERT_DETAILS d WHERE d.TRANSIT_ORDER_ALERT_ID = a.TRANSIT_ORDER_ALERT_ID),
                  N'' referencia(s) con OC en tránsito'')
      FROM dbo.TRANSIT_ORDER_ALERTS a
      JOIN dbo.customer_orders o ON o.CUSTOMER_ORDER_ID = a.CUSTOMER_ORDER_ID
      JOIN dbo.customers c ON c.CUSTOMER_ID = o.CUSTOMER_ID /*TRANSIT_ORDER_ALERT_END*/;';
    EXEC sp_executesql @d;
END
GO
DECLARE @d NVARCHAR(MAX) = OBJECT_DEFINITION(OBJECT_ID('dbo.VW_ALARM_LOG_VISUALIZATIONS'));
IF CHARINDEX('/*TRANSIT_ORDER_ALERT_BEGIN*/', @d) = 0
BEGIN
    SET @d = STUFF(@d, CHARINDEX('CREATE', @d), 6, 'ALTER');
    WHILE RIGHT(@d, 1) IN (CHAR(13), CHAR(10), CHAR(9), ' ', ';') SET @d = LEFT(@d, LEN(@d + 'x') - 2);
    SET @d = @d + N'
    /*TRANSIT_ORDER_ALERT_BEGIN*/ UNION ALL
    SELECT ''TRANSIT_ORDER_ALERT'', CAST(TRANSIT_ORDER_ALERT_ID AS VARCHAR(50)), EMPLOYEE_ID, VISUALIZED_DATE
      FROM dbo.VISUALIZED_TRANSIT_ORDER_ALERTS /*TRANSIT_ORDER_ALERT_END*/;';
    EXEC sp_executesql @d;
END
GO
SELECT TYPE_CODE, COUNT(*) N FROM dbo.VW_ALARM_LOG WHERE TYPE_CODE = 'TRANSIT_ORDER_ALERT' GROUP BY TYPE_CODE;
