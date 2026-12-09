/* =====================================================================================
   RQM Uppercase - Artículos y referencias en MAYÚSCULAS
   04 - SP_Normalize_Items_Uppercase
   -------------------------------------------------------------------------------------
   Normaliza en MAYÚSCULAS los datos existentes (NOTES no se toca):
     items           : INTERNAL_REFERENCE, ITEM_NAME, PROVIDER_REFERENCE, PROVIDER_ITEM_NAME
     item_references : REFERENCE_CODE, PROVIDER_REFERENCE_CODE, REFERENCE_NAME, PROVIDER_REFERENCE_NAME
   Solo toca filas cuyo valor difiere en comparación binaria (la collation es CI).

   @Execute = 0 (por defecto): simulación. No cambia nada; devuelve cuántas filas cambiarían
                               y cuántos registros se encolarían hacia las páginas promocionales.
   @Execute = 1              : aplica el cambio en UNA transacción:
     1. Respalda los valores originales en RQM_UPPERCASE_ITEMS_BACKUP y
        RQM_UPPERCASE_ITEM_REFERENCES_BACKUP (solo la primera vez por fila).
     2. Deshabilita los triggers HABILITADOS de items e item_references (los triggers vigentes
        asumen una sola fila en INSERTED/DELETED y fallarían o actuarían mal con un UPDATE
        masivo), actualiza en bloque y los vuelve a habilitar. Mientras dura la transacción,
        el bloqueo de esquema detiene cualquier guardado concurrente desde el sitio.
     3. Encola UN registro por fila cambiada hacia las páginas promocionales, con la misma
        regla de los triggers de integración:
          RITEMS       : artículo cambiado, activo y visible en catálogo.
          RITEMSXCOLOR : referencia cambiada y activa, de un artículo activo y visible.
          REXISTENCIAS : existencias en bodegas visibles de las referencias anteriores cuyo
                         REFERENCE_NAME cambió (columna Color).
   Ante cualquier error hace ROLLBACK completo (incluida la deshabilitación de triggers).
   Requiere el script 01. Reversa: Reversa\04 - Reversa SP normalizacion a mayusculas.sql
   ===================================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.SP_Normalize_Items_Uppercase
    @Execute BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF OBJECT_ID('dbo.RQM_UPPERCASE_ITEMS_BACKUP') IS NULL OR OBJECT_ID('dbo.RQM_UPPERCASE_ITEM_REFERENCES_BACKUP') IS NULL
        THROW 50001, 'Ejecute primero el script 01: no existen las tablas de respaldo.', 1;

    CREATE TABLE #Items (ITEM_ID INT NOT NULL PRIMARY KEY);
    CREATE TABLE #References (REFERENCE_ID INT NOT NULL PRIMARY KEY, NAME_CHANGED BIT NOT NULL);
    CREATE TABLE #Triggers (TABLE_NAME SYSNAME NOT NULL, TRIGGER_NAME SYSNAME NOT NULL);

    DECLARE @ItemsToQueue INT, @ReferencesToQueue INT, @StocksToQueue INT, @sql NVARCHAR(MAX);

    /* ---------- Filas a normalizar ---------- */
    INSERT INTO #Items (ITEM_ID)
         SELECT ITEM_ID
           FROM dbo.items
          WHERE INTERNAL_REFERENCE COLLATE Latin1_General_BIN <> UPPER(INTERNAL_REFERENCE) COLLATE Latin1_General_BIN
             OR ITEM_NAME          COLLATE Latin1_General_BIN <> UPPER(ITEM_NAME)          COLLATE Latin1_General_BIN
             OR PROVIDER_REFERENCE COLLATE Latin1_General_BIN <> UPPER(PROVIDER_REFERENCE) COLLATE Latin1_General_BIN
             OR PROVIDER_ITEM_NAME COLLATE Latin1_General_BIN <> UPPER(PROVIDER_ITEM_NAME) COLLATE Latin1_General_BIN;

    INSERT INTO #References (REFERENCE_ID, NAME_CHANGED)
         SELECT REFERENCE_ID,
                CASE WHEN REFERENCE_NAME COLLATE Latin1_General_BIN <> UPPER(REFERENCE_NAME) COLLATE Latin1_General_BIN THEN 1 ELSE 0 END
           FROM dbo.item_references
          WHERE REFERENCE_CODE          COLLATE Latin1_General_BIN <> UPPER(REFERENCE_CODE)          COLLATE Latin1_General_BIN
             OR PROVIDER_REFERENCE_CODE COLLATE Latin1_General_BIN <> UPPER(PROVIDER_REFERENCE_CODE) COLLATE Latin1_General_BIN
             OR REFERENCE_NAME          COLLATE Latin1_General_BIN <> UPPER(REFERENCE_NAME)          COLLATE Latin1_General_BIN
             OR PROVIDER_REFERENCE_NAME COLLATE Latin1_General_BIN <> UPPER(PROVIDER_REFERENCE_NAME) COLLATE Latin1_General_BIN;

    /* ---------- Envios que se generaran (misma regla de los triggers de integracion) ---------- */
    SELECT @ItemsToQueue = COUNT(*)
      FROM #Items t
      JOIN dbo.items a ON a.ITEM_ID = t.ITEM_ID
     WHERE a.IS_ACTIVE = 1 AND a.IS_CATALOG_VISIBLE = 1;

    SELECT @ReferencesToQueue = COUNT(*)
      FROM #References t
      JOIN dbo.item_references a ON a.REFERENCE_ID = t.REFERENCE_ID AND a.IS_ACTIVE = 1
      JOIN dbo.items b ON b.ITEM_ID = a.ITEM_ID AND b.IS_ACTIVE = 1 AND b.IS_CATALOG_VISIBLE = 1;

    SELECT @StocksToQueue = COUNT(*)
      FROM #References t
      JOIN dbo.item_references b ON b.REFERENCE_ID = t.REFERENCE_ID AND b.IS_ACTIVE = 1
      JOIN dbo.items c ON c.ITEM_ID = b.ITEM_ID AND c.IS_ACTIVE = 1 AND c.IS_CATALOG_VISIBLE = 1
      JOIN dbo.REFERENCES_WAREHOUSE a ON a.REFERENCE_ID = b.REFERENCE_ID
      JOIN dbo.WAREHOUSES d ON d.WAREHOUSE_ID = a.WAREHOUSE_ID AND d.IS_CATALOG_VISIBLE = 1
     WHERE t.NAME_CHANGED = 1;

    IF @Execute = 0
    BEGIN
        SELECT 'SIMULACION' AS MODO,
               (SELECT COUNT(*) FROM #Items)      AS ARTICULOS_A_NORMALIZAR,
               (SELECT COUNT(*) FROM #References) AS REFERENCIAS_A_NORMALIZAR,
               @ItemsToQueue      AS ENVIOS_RITEMS,
               @ReferencesToQueue AS ENVIOS_RITEMSXCOLOR,
               @StocksToQueue     AS ENVIOS_REXISTENCIAS;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        /* 1. Respaldo de valores originales (solo la primera vez por fila) */
        INSERT INTO dbo.RQM_UPPERCASE_ITEMS_BACKUP (ITEM_ID, INTERNAL_REFERENCE, ITEM_NAME, PROVIDER_REFERENCE, PROVIDER_ITEM_NAME)
             SELECT a.ITEM_ID, a.INTERNAL_REFERENCE, a.ITEM_NAME, a.PROVIDER_REFERENCE, a.PROVIDER_ITEM_NAME
               FROM dbo.items a
               JOIN #Items t ON t.ITEM_ID = a.ITEM_ID
              WHERE NOT EXISTS (SELECT 1 FROM dbo.RQM_UPPERCASE_ITEMS_BACKUP k WHERE k.ITEM_ID = a.ITEM_ID);

        INSERT INTO dbo.RQM_UPPERCASE_ITEM_REFERENCES_BACKUP (REFERENCE_ID, REFERENCE_CODE, PROVIDER_REFERENCE_CODE, REFERENCE_NAME, PROVIDER_REFERENCE_NAME)
             SELECT a.REFERENCE_ID, a.REFERENCE_CODE, a.PROVIDER_REFERENCE_CODE, a.REFERENCE_NAME, a.PROVIDER_REFERENCE_NAME
               FROM dbo.item_references a
               JOIN #References t ON t.REFERENCE_ID = a.REFERENCE_ID
              WHERE NOT EXISTS (SELECT 1 FROM dbo.RQM_UPPERCASE_ITEM_REFERENCES_BACKUP k WHERE k.REFERENCE_ID = a.REFERENCE_ID);

        /* 2. Deshabilita solo los triggers que estan habilitados, actualiza en bloque y los rehabilita */
        INSERT INTO #Triggers (TABLE_NAME, TRIGGER_NAME)
             SELECT OBJECT_NAME(parent_id), name
               FROM sys.triggers
              WHERE parent_id IN (OBJECT_ID('dbo.items'), OBJECT_ID('dbo.item_references'))
                AND is_disabled = 0;

        SELECT @sql = STRING_AGG(CAST(N'DISABLE TRIGGER dbo.' + QUOTENAME(TRIGGER_NAME) + N' ON dbo.' + QUOTENAME(TABLE_NAME) + N';' AS NVARCHAR(MAX)), N' ')
          FROM #Triggers;
        IF @sql IS NOT NULL EXEC sp_executesql @sql;

        UPDATE a
           SET INTERNAL_REFERENCE = UPPER(a.INTERNAL_REFERENCE),
               ITEM_NAME          = UPPER(a.ITEM_NAME),
               PROVIDER_REFERENCE = UPPER(a.PROVIDER_REFERENCE),
               PROVIDER_ITEM_NAME = UPPER(a.PROVIDER_ITEM_NAME)
          FROM dbo.items a
          JOIN #Items t ON t.ITEM_ID = a.ITEM_ID;

        UPDATE a
           SET REFERENCE_CODE          = UPPER(a.REFERENCE_CODE),
               PROVIDER_REFERENCE_CODE = UPPER(a.PROVIDER_REFERENCE_CODE),
               REFERENCE_NAME          = UPPER(a.REFERENCE_NAME),
               PROVIDER_REFERENCE_NAME = UPPER(a.PROVIDER_REFERENCE_NAME)
          FROM dbo.item_references a
          JOIN #References t ON t.REFERENCE_ID = a.REFERENCE_ID;

        SELECT @sql = STRING_AGG(CAST(N'ENABLE TRIGGER dbo.' + QUOTENAME(TRIGGER_NAME) + N' ON dbo.' + QUOTENAME(TABLE_NAME) + N';' AS NVARCHAR(MAX)), N' ')
          FROM #Triggers;
        IF @sql IS NOT NULL EXEC sp_executesql @sql;

        /* 3. Un envio por fila cambiada hacia las paginas promocionales (columnas iguales a los triggers de integracion) */
        INSERT INTO dbo.RITEMS (IDITEM, IDLINEA, REFINTERNA, NOMITEM, REFPROVEEDOR, NOMITEMPROV, COSTOFOB, IDMONEDA, OBSERVACIONES, INVENTARIOEXT, COSTOCIF, VOLUMEN,
                                PESO, IDUNIDADFOB, IDUNIDADCIF, PRODNAC, ACTIVO, CATALOGOVISIBLE, Accion)
             SELECT a.ITEM_ID, a.LINE_ID, a.INTERNAL_REFERENCE, a.ITEM_NAME, a.PROVIDER_REFERENCE, a.PROVIDER_ITEM_NAME,
                    a.FOB_COST, a.CURRENCY_ID, a.NOTES,
                    CASE WHEN a.IS_EXTERNAL_INVENTORY = 0 THEN 'N' WHEN a.IS_EXTERNAL_INVENTORY = 1 THEN 'S' ELSE NULL END,
                    a.CIF_COST, a.VOLUME, a.WEIGHT, a.FOB_MEASURE_UNIT_ID, a.CIF_MEASURE_UNIT_ID,
                    CASE WHEN a.IS_DOMESTIC_PRODUCT = 0 THEN 'N' WHEN a.IS_DOMESTIC_PRODUCT = 1 THEN 'S' ELSE NULL END,
                    CASE WHEN a.IS_ACTIVE = 0 THEN 'N' WHEN a.IS_ACTIVE = 1 THEN 'S' ELSE NULL END,
                    CASE WHEN a.IS_CATALOG_VISIBLE = 0 THEN 'N' WHEN a.IS_CATALOG_VISIBLE = 1 THEN 'S' ELSE NULL END,
                    'I'
               FROM dbo.items a
               JOIN #Items t ON t.ITEM_ID = a.ITEM_ID
              WHERE a.IS_ACTIVE = 1
                AND a.IS_CATALOG_VISIBLE = 1;
        SET @ItemsToQueue = @@ROWCOUNT;

        INSERT INTO dbo.RITEMSXCOLOR (IDITEMXCOLOR, IDITEM, REFITEMXCOLOR, REFINTITEMXCOLOR, NOMCOLOR, NOMITEMXCOLORPROV, OBSERVACIONES,
                                      COLOR, CANTPEDIDA, CANTIDAD, CANTRESERVADA, CANTPEDIDAPAN, CANTRESERVADAPAN, CANTIDADPAN, ACTIVO,
                                      AGOTADO, CANTPROCESO, Accion)
             SELECT a.REFERENCE_ID, a.ITEM_ID, a.REFERENCE_CODE, a.PROVIDER_REFERENCE_CODE, a.REFERENCE_NAME, a.PROVIDER_REFERENCE_NAME, a.NOTES,
                    a.REFERENCE_NAME, a.ORDERED_QUANTITY, a.INVENTORY_QUANTITY, a.RESERVED_QUANTITY, 0, 0, 0,
                    CASE a.IS_ACTIVE WHEN 0 THEN 'N' WHEN 1 THEN 'S' ELSE NULL END,
                    CASE a.IS_SOLD_OUT WHEN 0 THEN 'N' WHEN 1 THEN 'S' ELSE NULL END, a.WORK_IN_PROCESS_QUANTITY, 'I'
               FROM dbo.item_references a
               JOIN #References t ON t.REFERENCE_ID = a.REFERENCE_ID
               JOIN dbo.items b ON b.ITEM_ID = a.ITEM_ID AND b.IS_ACTIVE = 1 AND b.IS_CATALOG_VISIBLE = 1
              WHERE a.IS_ACTIVE = 1;
        SET @ReferencesToQueue = @@ROWCOUNT;

        INSERT INTO dbo.REXISTENCIAS (IdItemxColor, IdItem, IdBodega, Cantidad, Color, bodega, Accion)
             SELECT b.REFERENCE_ID, b.ITEM_ID, a.WAREHOUSE_ID, a.QUANTITY, b.REFERENCE_NAME, d.WAREHOUSE_NAME, 'I'
               FROM #References t
               JOIN dbo.item_references b ON b.REFERENCE_ID = t.REFERENCE_ID AND b.IS_ACTIVE = 1
               JOIN dbo.items c ON c.ITEM_ID = b.ITEM_ID AND c.IS_ACTIVE = 1 AND c.IS_CATALOG_VISIBLE = 1
               JOIN dbo.REFERENCES_WAREHOUSE a ON a.REFERENCE_ID = b.REFERENCE_ID
               JOIN dbo.WAREHOUSES d ON d.WAREHOUSE_ID = a.WAREHOUSE_ID AND d.IS_CATALOG_VISIBLE = 1
              WHERE t.NAME_CHANGED = 1;
        SET @StocksToQueue = @@ROWCOUNT;

        COMMIT TRANSACTION;

        SELECT 'EJECUTADO' AS MODO,
               (SELECT COUNT(*) FROM #Items)      AS ARTICULOS_NORMALIZADOS,
               (SELECT COUNT(*) FROM #References) AS REFERENCIAS_NORMALIZADAS,
               @ItemsToQueue      AS ENVIOS_RITEMS,
               @ReferencesToQueue AS ENVIOS_RITEMSXCOLOR,
               @StocksToQueue     AS ENVIOS_REXISTENCIAS;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
