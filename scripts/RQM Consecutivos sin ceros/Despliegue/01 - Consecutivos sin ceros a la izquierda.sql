/* =====================================================================================
   RQM Consecutivos sin ceros (Aldebaran.Web v7.2.2)
   -------------------------------------------------------------------------------------
   Los consecutivos de referencia interna se sugieren como número entero: SO-93 y no SO-093.
   Aplica a todos los códigos. No cambia tablas, datos ni artículos: solo el texto que devuelven los 2 SP.
   Requiere el script 20 del RQM Complemento Consulta de Logs. Re-ejecutable.
   Reversa: Reversa\01 - Reversa consecutivos sin ceros.sql
   ===================================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* Consultar: depura las usadas y devuelve las disponibles */
CREATE OR ALTER PROCEDURE dbo.SP_GET_AVAILABLE_INTERNAL_REFERENCE_CONSECUTIVES
    @Code VARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Code = UPPER(LTRIM(RTRIM(@Code)));

    BEGIN TRANSACTION;
        EXEC dbo.SP_PURGE_USED_INTERNAL_REFERENCE_CONSECUTIVES @Code;
    COMMIT TRANSACTION;

    SELECT c.CODE AS Code,
           c.CONSECUTIVE AS Consecutive,
           c.CODE + '-' + CAST(c.CONSECUTIVE AS VARCHAR(10)) AS InternalReference,
           CAST(0 AS BIT) AS IsNew
      FROM dbo.INTERNAL_REFERENCE_CONSECUTIVES c
     WHERE c.CODE = @Code
     ORDER BY c.CONSECUTIVE;
END
GO

/* Generar: completa hasta @Quantity disponibles. Crea (@Quantity - disponibles) consecutivos seguidos a partir
   del mayor entre los disponibles y los usados en artículos + 1, sin pasar de 9999. Devuelve todos los
   disponibles (IsNew = 1 los creados). Las validaciones repiten las de la aplicación (defensa en la BD). */
CREATE OR ALTER PROCEDURE dbo.SP_GENERATE_INTERNAL_REFERENCE_CONSECUTIVES
    @Code     VARCHAR(10),
    @Quantity INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Code = UPPER(LTRIM(RTRIM(@Code)));

    IF @Code IS NULL OR LEN(@Code) = 0
        THROW 50100, N'El código es obligatorio.', 1;
    IF LEN(@Code) > 5
        THROW 50103, N'El código puede tener máximo 5 caracteres.', 1;
    IF @Code LIKE '%[^A-Z0-9Ñ ]%' OR CHARINDEX('  ', @Code) > 0
        THROW 50104, N'El código solo admite letras, números y un espacio entre palabras (sin guion ni otros signos).', 1;
    IF @Quantity IS NULL OR @Quantity < 1 OR @Quantity > 1000
        THROW 50101, N'La cantidad debe estar entre 1 y 1000.', 1;

    DECLARE @Last INT, @Available INT, @ToCreate INT, @Msg NVARCHAR(400);

    BEGIN TRANSACTION;

        /* Bloqueo por código: serializa generaciones concurrentes del mismo código */
        IF NOT EXISTS (SELECT 1 FROM dbo.INTERNAL_REFERENCE_CODES WITH (UPDLOCK, HOLDLOCK) WHERE CODE = @Code)
            INSERT INTO dbo.INTERNAL_REFERENCE_CODES (CODE) VALUES (@Code);

        EXEC dbo.SP_PURGE_USED_INTERNAL_REFERENCE_CONSECUTIVES @Code;

        SELECT @Available = COUNT(*) FROM dbo.INTERNAL_REFERENCE_CONSECUTIVES WITH (UPDLOCK, HOLDLOCK) WHERE CODE = @Code;
        SET @ToCreate = CASE WHEN @Quantity > @Available THEN @Quantity - @Available ELSE 0 END;

        SELECT @Last = MAX(x.CONSECUTIVE)
          FROM (SELECT c.CONSECUTIVE FROM dbo.INTERNAL_REFERENCE_CONSECUTIVES c WHERE c.CODE = @Code
                UNION ALL
                SELECT u.CONSECUTIVE FROM dbo.FN_INTERNAL_REFERENCE_USED_CONSECUTIVES(@Code) u) x;
        SET @Last = ISNULL(@Last, 0);

        IF @Last + @ToCreate > 9999
        BEGIN
            SET @Msg = N'El código ' + @Code + N' llega como máximo a ' + @Code + N'-9999: solo se pueden generar '
                     + CAST(9999 - @Last AS NVARCHAR(10)) + N' consecutivo(s) más.';
            THROW 50102, @Msg, 1;
        END

        IF @ToCreate > 0
        BEGIN
            ;WITH n AS (SELECT TOP (@ToCreate) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k
                          FROM sys.all_objects a CROSS JOIN sys.all_objects b)
            INSERT INTO dbo.INTERNAL_REFERENCE_CONSECUTIVES (CODE, CONSECUTIVE)
            SELECT @Code, @Last + k FROM n;
        END

    COMMIT TRANSACTION;

    SELECT c.CODE AS Code,
           c.CONSECUTIVE AS Consecutive,
           c.CODE + '-' + CAST(c.CONSECUTIVE AS VARCHAR(10)) AS InternalReference,
           CAST(CASE WHEN c.CONSECUTIVE > @Last THEN 1 ELSE 0 END AS BIT) AS IsNew
      FROM dbo.INTERNAL_REFERENCE_CONSECUTIVES c
     WHERE c.CODE = @Code
     ORDER BY c.CONSECUTIVE;
END
GO
