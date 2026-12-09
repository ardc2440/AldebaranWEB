/* =====================================================================================
   RQM Uppercase - Artículos y referencias en MAYÚSCULAS
   05 - Ejecución de la normalización (una sola vez, en ventana sin usuarios)
   -------------------------------------------------------------------------------------
   Paso 1: simulación. Revise los conteos antes de seguir.
   Paso 2: ejecución real (descomentar). Re-ejecutable: la segunda vez no encuentra filas.
   Paso 3: verificación. Las dos consultas deben devolver 0.
   Reversa de datos: Reversa\05 - Reversa datos normalizados.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO

-- Paso 1: simulación (no cambia nada)
EXEC dbo.SP_Normalize_Items_Uppercase @Execute = 0;
GO

-- Paso 2: ejecución real
-- EXEC dbo.SP_Normalize_Items_Uppercase @Execute = 1;
-- GO

-- Paso 3: verificación (ambas en 0)
SELECT COUNT(*) AS ARTICULOS_CON_MINUSCULAS
  FROM dbo.items
 WHERE INTERNAL_REFERENCE COLLATE Latin1_General_BIN <> UPPER(INTERNAL_REFERENCE) COLLATE Latin1_General_BIN
    OR ITEM_NAME          COLLATE Latin1_General_BIN <> UPPER(ITEM_NAME)          COLLATE Latin1_General_BIN
    OR PROVIDER_REFERENCE COLLATE Latin1_General_BIN <> UPPER(PROVIDER_REFERENCE) COLLATE Latin1_General_BIN
    OR PROVIDER_ITEM_NAME COLLATE Latin1_General_BIN <> UPPER(PROVIDER_ITEM_NAME) COLLATE Latin1_General_BIN;

SELECT COUNT(*) AS REFERENCIAS_CON_MINUSCULAS
  FROM dbo.item_references
 WHERE REFERENCE_CODE          COLLATE Latin1_General_BIN <> UPPER(REFERENCE_CODE)          COLLATE Latin1_General_BIN
    OR PROVIDER_REFERENCE_CODE COLLATE Latin1_General_BIN <> UPPER(PROVIDER_REFERENCE_CODE) COLLATE Latin1_General_BIN
    OR REFERENCE_NAME          COLLATE Latin1_General_BIN <> UPPER(REFERENCE_NAME)          COLLATE Latin1_General_BIN
    OR PROVIDER_REFERENCE_NAME COLLATE Latin1_General_BIN <> UPPER(PROVIDER_REFERENCE_NAME) COLLATE Latin1_General_BIN;

-- Triggers de items e item_references: todos deben seguir habilitados (is_disabled = 0)
SELECT OBJECT_NAME(parent_id) AS TABLA, name AS TRIGGER_NAME, is_disabled
  FROM sys.triggers
 WHERE parent_id IN (OBJECT_ID('dbo.items'), OBJECT_ID('dbo.item_references'));
GO
