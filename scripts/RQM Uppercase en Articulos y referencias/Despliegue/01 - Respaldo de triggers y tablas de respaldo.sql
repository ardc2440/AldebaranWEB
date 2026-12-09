/* =====================================================================================
   RQM Uppercase - Artículos y referencias en MAYÚSCULAS
   01 - Respaldo de triggers y tablas de respaldo
   -------------------------------------------------------------------------------------
   - RQM_UPPERCASE_OBJECT_BACKUP           : definición vigente de TRGINSERTRITEMS y
                                             TRGINSERTRITEMSXCOLOR (la usa la reversa 02/03).
   - RQM_UPPERCASE_ITEMS_BACKUP            : valores originales de los artículos que
                                             normalice el SP (script 04).
   - RQM_UPPERCASE_ITEM_REFERENCES_BACKUP  : valores originales de las referencias.
   Solo respalda lo que no exista: re-ejecutable y nunca sobreescribe el respaldo original.
   Reversa: Reversa\01 - Reversa tablas de respaldo.sql (ejecutar de último).
   ===================================================================================== */
SET NOCOUNT ON;
GO

IF OBJECT_ID('dbo.RQM_UPPERCASE_OBJECT_BACKUP') IS NULL
    CREATE TABLE dbo.RQM_UPPERCASE_OBJECT_BACKUP (
        OBJECT_NAME SYSNAME       NOT NULL CONSTRAINT PK_RQM_UPPERCASE_OBJECT_BACKUP PRIMARY KEY,
        OBJECT_TYPE VARCHAR(60)   NOT NULL,
        DEFINITION  NVARCHAR(MAX) NOT NULL,
        BACKUP_DATE DATETIME      NOT NULL CONSTRAINT DF_RQM_UPPERCASE_OBJECT_BACKUP_DATE DEFAULT (GETDATE()));
GO

INSERT INTO dbo.RQM_UPPERCASE_OBJECT_BACKUP (OBJECT_NAME, OBJECT_TYPE, DEFINITION)
     SELECT o.name, o.type_desc, m.definition
       FROM sys.objects o
       JOIN sys.sql_modules m ON m.object_id = o.object_id
      WHERE o.name IN ('TRGINSERTRITEMS', 'TRGINSERTRITEMSXCOLOR')
        AND NOT EXISTS (SELECT 1 FROM dbo.RQM_UPPERCASE_OBJECT_BACKUP b WHERE b.OBJECT_NAME = o.name);
GO

IF OBJECT_ID('dbo.RQM_UPPERCASE_ITEMS_BACKUP') IS NULL
    CREATE TABLE dbo.RQM_UPPERCASE_ITEMS_BACKUP (
        ITEM_ID            INT          NOT NULL CONSTRAINT PK_RQM_UPPERCASE_ITEMS_BACKUP PRIMARY KEY,
        INTERNAL_REFERENCE VARCHAR(10)  NULL,
        ITEM_NAME          VARCHAR(50)  NULL,
        PROVIDER_REFERENCE VARCHAR(27)  NULL,
        PROVIDER_ITEM_NAME VARCHAR(50)  NULL,
        BACKUP_DATE        DATETIME     NOT NULL CONSTRAINT DF_RQM_UPPERCASE_ITEMS_BACKUP_DATE DEFAULT (GETDATE()));
GO

IF OBJECT_ID('dbo.RQM_UPPERCASE_ITEM_REFERENCES_BACKUP') IS NULL
    CREATE TABLE dbo.RQM_UPPERCASE_ITEM_REFERENCES_BACKUP (
        REFERENCE_ID            INT          NOT NULL CONSTRAINT PK_RQM_UPPERCASE_ITEM_REFERENCES_BACKUP PRIMARY KEY,
        REFERENCE_CODE          VARCHAR(30)  NULL,
        PROVIDER_REFERENCE_CODE VARCHAR(10)  NULL,
        REFERENCE_NAME          VARCHAR(30)  NULL,
        PROVIDER_REFERENCE_NAME VARCHAR(30)  NULL,
        BACKUP_DATE             DATETIME     NOT NULL CONSTRAINT DF_RQM_UPPERCASE_ITEM_REFERENCES_BACKUP_DATE DEFAULT (GETDATE()));
GO

-- Verificación: deben quedar 2 triggers respaldados.
SELECT OBJECT_NAME, OBJECT_TYPE, BACKUP_DATE FROM dbo.RQM_UPPERCASE_OBJECT_BACKUP;
GO
