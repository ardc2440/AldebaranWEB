/* =====================================================================================
   RQM Uppercase - Reversa 03
   Restaura TRGINSERTRITEMSXCOLOR (tabla item_references) con la definición respaldada en RQM_UPPERCASE_OBJECT_BACKUP.
   Ejecutar DESPUÉS de la reversa 05 (si se ejecutó la normalización) y la reversa 04.
   ===================================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @definition NVARCHAR(MAX) = (SELECT DEFINITION FROM dbo.RQM_UPPERCASE_OBJECT_BACKUP WHERE OBJECT_NAME = 'TRGINSERTRITEMSXCOLOR');
IF @definition IS NULL
    THROW 50001, 'No existe respaldo de TRGINSERTRITEMSXCOLOR en RQM_UPPERCASE_OBJECT_BACKUP.', 1;

BEGIN TRANSACTION;
    IF OBJECT_ID('dbo.TRGINSERTRITEMSXCOLOR', 'TR') IS NOT NULL
        DROP TRIGGER dbo.TRGINSERTRITEMSXCOLOR;
    EXEC sp_executesql @definition;
COMMIT TRANSACTION;
GO

-- Verificación: debe existir y no contener la marca del RQM (0 = restaurado).
SELECT name, is_disabled,
       CASE WHEN OBJECT_DEFINITION(object_id) LIKE '%RQM Uppercase%' THEN 1 ELSE 0 END AS CONTIENE_RQM_UPPERCASE
  FROM sys.triggers WHERE name = 'TRGINSERTRITEMSXCOLOR';
GO
