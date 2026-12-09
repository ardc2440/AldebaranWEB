/* =====================================================================================
   RQM Uppercase - Pruebas automáticas en BD (todas terminan en ROLLBACK: no dejan cambios)
   Requiere los scripts 01 a 04 desplegados. Resultado esperado en comentarios.
   ===================================================================================== */
SET NOCOUNT ON;
GO

/* ---------- P1. Edición de referencia y de artículo: un solo envío, en MAYÚSCULAS ----------
   Esperado: ref en tabla y NOMCOLOR enviado en MAYÚSCULAS, 1 envío RITEMSXCOLOR;
             item en tabla y NOMITEM enviado en MAYÚSCULAS, 1 envío RITEMS;
             hijos reenviados N de N y 0 con minúscula. */
DECLARE @item int = (SELECT TOP 1 ITEM_ID FROM items WHERE IS_ACTIVE=1 AND IS_CATALOG_VISIBLE=1 ORDER BY ITEM_ID);
DECLARE @ref int = (SELECT TOP 1 r.REFERENCE_ID FROM item_references r JOIN items i ON i.ITEM_ID=r.ITEM_ID AND i.IS_ACTIVE=1 AND i.IS_CATALOG_VISIBLE=1 WHERE r.IS_ACTIVE=1 ORDER BY r.REFERENCE_ID);
DECLARE @ri int=(SELECT ISNULL(MAX(ID),0) FROM RITEMS), @rx int=(SELECT ISNULL(MAX(ID),0) FROM RITEMSXCOLOR);
DECLARE @res TABLE (prueba varchar(60), valor nvarchar(200));
BEGIN TRAN;
  UPDATE item_references SET REFERENCE_NAME = LOWER(REFERENCE_NAME) WHERE REFERENCE_ID=@ref;
  INSERT @res SELECT 'ref nombre en tabla', REFERENCE_NAME FROM item_references WHERE REFERENCE_ID=@ref;
  INSERT @res SELECT 'ref envios RITEMSXCOLOR', CAST(COUNT(*) AS varchar) FROM RITEMSXCOLOR WHERE ID>@rx AND IDITEMXCOLOR=@ref;
  INSERT @res SELECT 'ref NOMCOLOR enviado', MAX(NOMCOLOR) FROM RITEMSXCOLOR WHERE ID>@rx AND IDITEMXCOLOR=@ref;
  SET @rx=(SELECT ISNULL(MAX(ID),0) FROM RITEMSXCOLOR);
  UPDATE items SET ITEM_NAME = LOWER(ITEM_NAME) WHERE ITEM_ID=@item;
  INSERT @res SELECT 'item nombre en tabla', ITEM_NAME FROM items WHERE ITEM_ID=@item;
  INSERT @res SELECT 'item envios RITEMS', CAST(COUNT(*) AS varchar) FROM RITEMS WHERE ID>@ri AND IDITEM=@item;
  INSERT @res SELECT 'item NOMITEM enviado', MAX(NOMITEM) FROM RITEMS WHERE ID>@ri AND IDITEM=@item;
  INSERT @res SELECT 'item hijos reenviados', CAST(COUNT(*) AS varchar) + ' de ' + (SELECT CAST(COUNT(*) AS varchar) FROM item_references WHERE ITEM_ID=@item AND IS_ACTIVE=1) FROM RITEMSXCOLOR WHERE ID>@rx AND IDITEM=@item;
  INSERT @res SELECT 'item hijos enviados con minuscula', CAST(COUNT(*) AS varchar) FROM RITEMSXCOLOR WHERE ID>@rx AND IDITEM=@item AND NOMCOLOR COLLATE Latin1_General_BIN <> UPPER(NOMCOLOR) COLLATE Latin1_General_BIN;
ROLLBACK;
SELECT * FROM @res;
GO

/* ---------- P2. Creación de artículo y referencia (mismo patrón de EF Core 7 con HasTrigger) ----------
   Esperado: @@ROWCOUNT = 1 y SCOPE_IDENTITY con el id nuevo (EF no falla), valores en MAYÚSCULAS
             (incluye Ñ y tildes), 1 envío RITEMS, 1 envío RITEMSXCOLOR, bodegas creadas por
             TRGINSERTREFERENCESWAREHOUSE. */
DECLARE @cols nvarchar(max), @rcols nvarchar(max), @sql nvarchar(max);
SELECT @cols = STRING_AGG(QUOTENAME(name), ',') FROM sys.columns WHERE object_id=OBJECT_ID('items') AND is_identity=0 AND is_computed=0 AND name NOT IN ('INTERNAL_REFERENCE','ITEM_NAME','PROVIDER_ITEM_NAME','IS_ACTIVE','IS_CATALOG_VISIBLE');
SELECT @rcols = STRING_AGG(QUOTENAME(name), ',') FROM sys.columns WHERE object_id=OBJECT_ID('item_references') AND is_identity=0 AND is_computed=0 AND name NOT IN ('ITEM_ID','REFERENCE_CODE','REFERENCE_NAME','PROVIDER_REFERENCE_NAME','IS_ACTIVE');
SET @sql = N'
DECLARE @res TABLE (prueba varchar(60), valor nvarchar(200));
DECLARE @ri int=(SELECT ISNULL(MAX(ID),0) FROM RITEMS), @rx int=(SELECT ISNULL(MAX(ID),0) FROM RITEMSXCOLOR), @id int, @rid int, @rc int;
BEGIN TRAN;
  INSERT INTO items (INTERNAL_REFERENCE, ITEM_NAME, PROVIDER_ITEM_NAME, IS_ACTIVE, IS_CATALOG_VISIBLE,' + @cols + N')
  SELECT TOP 1 ''zq-rqm1'', ''prueba rqm uppercase ñandú'', ''proveedor prueba'', 1, 1,' + @cols + N' FROM items WHERE IS_ACTIVE=1 ORDER BY ITEM_ID;
  SELECT @rc=@@ROWCOUNT, @id = SCOPE_IDENTITY();
  INSERT @res VALUES (''insert item @@ROWCOUNT / SCOPE_IDENTITY'', CONCAT(@rc, '' / '', @id));
  INSERT @res SELECT ''item en tabla'', INTERNAL_REFERENCE + '' | '' + ITEM_NAME + '' | '' + PROVIDER_ITEM_NAME FROM items WHERE ITEM_ID=@id;
  INSERT @res SELECT ''item envios RITEMS'', CAST(COUNT(*) AS varchar) + '' '' + ISNULL(MAX(NOMITEM),'''') FROM RITEMS WHERE ID>@ri AND IDITEM=@id;
  INSERT INTO item_references (ITEM_ID, REFERENCE_CODE, REFERENCE_NAME, PROVIDER_REFERENCE_NAME, IS_ACTIVE,' + @rcols + N')
  SELECT TOP 1 @id, ''zq-01'', ''azul rey'', ''blue'', 1,' + @rcols + N' FROM item_references WHERE IS_ACTIVE=1 ORDER BY REFERENCE_ID;
  SELECT @rc=@@ROWCOUNT, @rid = SCOPE_IDENTITY();
  INSERT @res VALUES (''insert ref @@ROWCOUNT / SCOPE_IDENTITY'', CONCAT(@rc, '' / '', @rid));
  INSERT @res SELECT ''ref en tabla'', REFERENCE_CODE + '' | '' + REFERENCE_NAME + '' | '' + PROVIDER_REFERENCE_NAME FROM item_references WHERE REFERENCE_ID=@rid;
  INSERT @res SELECT ''ref envios RITEMSXCOLOR'', CAST(COUNT(*) AS varchar) + '' '' + ISNULL(MAX(NOMCOLOR),'''') FROM RITEMSXCOLOR WHERE ID>@rx AND IDITEMXCOLOR=@rid;
  INSERT @res SELECT ''ref bodegas creadas'', CAST(COUNT(*) AS varchar) FROM REFERENCES_WAREHOUSE WHERE REFERENCE_ID=@rid;
ROLLBACK;
SELECT * FROM @res;';
EXEC sp_executesql @sql;
GO

/* ---------- P3. Ejecución real del SP dentro de una transacción que se revierte ----------
   Esperado: 0 artículos y 0 referencias con minúscula; envíos sin IDs repetidos;
             0 triggers deshabilitados durante y después; respaldo vacío tras el ROLLBACK. */
DECLARE @res TABLE (k varchar(60), v varchar(100));
DECLARE @ri int=(SELECT ISNULL(MAX(ID),0) FROM RITEMS), @rx int=(SELECT ISNULL(MAX(ID),0) FROM RITEMSXCOLOR), @re int=(SELECT ISNULL(MAX(ID),0) FROM REXISTENCIAS);
CREATE TABLE #o (MODO varchar(20), A int, R int, E1 int, E2 int, E3 int);
BEGIN TRAN;
  INSERT #o EXEC dbo.SP_Normalize_Items_Uppercase @Execute = 1;
  INSERT @res SELECT 'resultado SP', CONCAT(MODO,' items=',A,' refs=',R,' RITEMS=',E1,' RITEMSXCOLOR=',E2,' REXIST=',E3) FROM #o;
  INSERT @res SELECT 'items con minuscula', COUNT(*) FROM items WHERE ITEM_NAME COLLATE Latin1_General_BIN <> UPPER(ITEM_NAME) COLLATE Latin1_General_BIN OR INTERNAL_REFERENCE COLLATE Latin1_General_BIN <> UPPER(INTERNAL_REFERENCE) COLLATE Latin1_General_BIN OR PROVIDER_REFERENCE COLLATE Latin1_General_BIN <> UPPER(PROVIDER_REFERENCE) COLLATE Latin1_General_BIN OR PROVIDER_ITEM_NAME COLLATE Latin1_General_BIN <> UPPER(PROVIDER_ITEM_NAME) COLLATE Latin1_General_BIN;
  INSERT @res SELECT 'refs con minuscula', COUNT(*) FROM item_references WHERE REFERENCE_NAME COLLATE Latin1_General_BIN <> UPPER(REFERENCE_NAME) COLLATE Latin1_General_BIN OR REFERENCE_CODE COLLATE Latin1_General_BIN <> UPPER(REFERENCE_CODE) COLLATE Latin1_General_BIN OR PROVIDER_REFERENCE_CODE COLLATE Latin1_General_BIN <> UPPER(PROVIDER_REFERENCE_CODE) COLLATE Latin1_General_BIN OR PROVIDER_REFERENCE_NAME COLLATE Latin1_General_BIN <> UPPER(PROVIDER_REFERENCE_NAME) COLLATE Latin1_General_BIN;
  INSERT @res SELECT 'RITEMS nuevos / IDITEM repetidos', CONCAT(COUNT(*),' / ',COUNT(*)-COUNT(DISTINCT IDITEM)) FROM RITEMS WHERE ID>@ri;
  INSERT @res SELECT 'RITEMSXCOLOR nuevos / repetidos', CONCAT(COUNT(*),' / ',COUNT(*)-COUNT(DISTINCT IDITEMXCOLOR)) FROM RITEMSXCOLOR WHERE ID>@rx;
  INSERT @res SELECT 'REXISTENCIAS nuevos', COUNT(*) FROM REXISTENCIAS WHERE ID>@re;
  INSERT @res SELECT 'triggers deshabilitados', COUNT(*) FROM sys.triggers WHERE parent_id IN (OBJECT_ID('items'),OBJECT_ID('item_references')) AND is_disabled=1;
ROLLBACK;
INSERT @res SELECT 'tras rollback: triggers deshabilitados', COUNT(*) FROM sys.triggers WHERE parent_id IN (OBJECT_ID('items'),OBJECT_ID('item_references')) AND is_disabled=1;
INSERT @res SELECT 'tras rollback: respaldo items', COUNT(*) FROM RQM_UPPERCASE_ITEMS_BACKUP;
SELECT * FROM @res;
DROP TABLE #o;
GO
