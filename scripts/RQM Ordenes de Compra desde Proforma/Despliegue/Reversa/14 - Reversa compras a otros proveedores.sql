/* Reversa de 14 - Compras a otros proveedores.sql (objeto nuevo: se elimina). Re-ejecutable. */
SET NOCOUNT ON;
GO
DROP PROCEDURE IF EXISTS dbo.SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES;
GO
SELECT CASE WHEN OBJECT_ID('dbo.SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES') IS NULL THEN 'Reversa OK' ELSE 'ERROR: el SP sigue existiendo' END AS Resultado;
GO
