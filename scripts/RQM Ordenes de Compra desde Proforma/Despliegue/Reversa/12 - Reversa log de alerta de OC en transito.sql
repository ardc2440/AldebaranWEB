/* Reversa de 12 - Log de alerta de OC en transito.sql: quita el bloque de la alerta de las vistas y el tipo de la consulta. */
SET NOCOUNT ON;
GO
DECLARE @v SYSNAME, @d NVARCHAR(MAX), @i INT, @j INT;
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT N'dbo.VW_ALARM_LOG' UNION ALL SELECT N'dbo.VW_ALARM_LOG_VISUALIZATIONS';
OPEN c; FETCH NEXT FROM c INTO @v;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @d = OBJECT_DEFINITION(OBJECT_ID(@v));
    SET @i = CHARINDEX('/*TRANSIT_ORDER_ALERT_BEGIN*/', @d);
    SET @j = CHARINDEX('/*TRANSIT_ORDER_ALERT_END*/', @d);
    IF @i > 0 AND @j > @i
    BEGIN
        SET @d = STUFF(@d, @i, @j + LEN('/*TRANSIT_ORDER_ALERT_END*/') - @i, '');
        SET @d = STUFF(@d, CHARINDEX('CREATE', @d), 6, 'ALTER');
        EXEC sp_executesql @d;
    END
    FETCH NEXT FROM c INTO @v;
END
CLOSE c; DEALLOCATE c;
GO
DELETE FROM dbo.ALARM_VISUALIZATION_LOG_TYPES WHERE CODE = 'TRANSIT_ORDER_ALERT';
GO
