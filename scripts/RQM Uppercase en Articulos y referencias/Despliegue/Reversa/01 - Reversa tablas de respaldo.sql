/* =====================================================================================
   RQM Uppercase - Reversa 01 (ejecutar de ÚLTIMO)
   Elimina las tablas de respaldo del RQM. Antes de ejecutarla confirme que las reversas
   05, 04, 03 y 02 terminaron bien: después ya no hay cómo restaurar los valores originales.
   ===================================================================================== */
SET NOCOUNT ON;
GO

IF OBJECT_ID('dbo.RQM_UPPERCASE_ITEM_REFERENCES_BACKUP', 'U') IS NOT NULL DROP TABLE dbo.RQM_UPPERCASE_ITEM_REFERENCES_BACKUP;
IF OBJECT_ID('dbo.RQM_UPPERCASE_ITEMS_BACKUP', 'U') IS NOT NULL DROP TABLE dbo.RQM_UPPERCASE_ITEMS_BACKUP;
IF OBJECT_ID('dbo.RQM_UPPERCASE_OBJECT_BACKUP', 'U') IS NOT NULL DROP TABLE dbo.RQM_UPPERCASE_OBJECT_BACKUP;
GO
