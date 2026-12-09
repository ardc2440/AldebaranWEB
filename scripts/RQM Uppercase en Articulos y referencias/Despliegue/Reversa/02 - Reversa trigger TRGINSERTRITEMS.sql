/* =====================================================================================
   RQM Uppercase - Reversa 02
   Restaura TRGINSERTRITEMS (tabla items) con la definición respaldada en RQM_UPPERCASE_OBJECT_BACKUP.
   Ejecutar DESPUÉS de la reversa 05 (si se ejecutó la normalización) y la reversa 04.
   ===================================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @definition NVARCHAR(MAX) = (SELECT DEFINITION FROM dbo.RQM_UPPERCASE_OBJECT_BACKUP WHERE OBJECT_NAME = 'TRGINSERTRITEMS');
IF @definition IS NULL
    THROW 50001, 'No existe respaldo de TRGINSERTRITEMS en RQM_UPPERCASE_OBJECT_BACKUP.', 1;

BEGIN TRANSACTION;
    IF OBJECT_ID('dbo.TRGINSERTRITEMS', 'TR') IS NOT NULL
        DROP TRIGGER dbo.TRGINSERTRITEMS;
    EXEC sp_executesql @definition;
COMMIT TRANSACTION;
GO

-- Verificación: debe existir y no contener la marca del RQM (0 = restaurado).
SELECT name, is_disabled,
       CASE WHEN OBJECT_DEFINITION(object_id) LIKE '%RQM Uppercase%' THEN 1 ELSE 0 END AS CONTIENE_RQM_UPPERCASE
  FROM sys.triggers WHERE name = 'TRGINSERTRITEMS';
GO
