/* =====================================================================================
   RQM Uppercase - Reversa 04
   Elimina SP_Normalize_Items_Uppercase. Ejecutar DESPUÉS de la reversa 05.
   ===================================================================================== */
SET NOCOUNT ON;
GO

IF OBJECT_ID('dbo.SP_Normalize_Items_Uppercase', 'P') IS NOT NULL
    DROP PROCEDURE dbo.SP_Normalize_Items_Uppercase;
GO
