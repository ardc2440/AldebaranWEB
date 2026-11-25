/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - T9
   Precarga del diccionario de referencias con los nombres de referencia más usados en Aldebaran
   (colores, materiales y variantes) y sus términos habituales en las proformas (inglés y español).
   Solo inserta lo que no existe; no modifica ni borra lo que PROMOS haya administrado.
   Los nombres en español iguales al de la referencia no se registran: la comparación directa
   con el nombre de la referencia se hace siempre. Los errores de escritura (p. ej. "sliver") los
   tolera la aplicación sin necesidad de registrarlos.
   Requiere el script 04. Re-ejecutable. Reversa: incluida en Reversa\04 (elimina la tabla).
   ===================================================================================== */
SET NOCOUNT ON;
GO
DECLARE @seed TABLE (SOURCE_TERM VARCHAR(50), REFERENCE_NAME VARCHAR(50));
INSERT INTO @seed VALUES
 ('black','Negro'), ('black','Negra'),
 ('white','Blanco'), ('white','Blanca'),
 ('blue','Azul'),
 ('red','Rojo'), ('red','Roja'),
 ('green','Verde'),
 ('yellow','Amarillo'), ('yellow','Amarilla'),
 ('grey','Gris'), ('gray','Gris'),
 ('silver','Silver'), ('plata','Silver'), ('plateado','Silver'),
 ('natural','Natural'),
 ('orange','Naranja'),
 ('royal blue','Azul Royal'), ('royal blue','Azul rey'), ('royal','Azul Royal'), ('royal','Azul rey'),
 ('dark blue','Azul Oscuro'), ('navy','Azul Oscuro'), ('navy blue','Azul Oscuro'),
 ('light blue','Azul claro'), ('sky blue','Azul claro'),
 ('purple','Morado'), ('violet','Morado'),
 ('transparent','Transparente'), ('clear','Transparente'),
 ('dark grey','Gris oscuro'), ('dark gray','Gris oscuro'),
 ('light grey','Gris Claro'), ('light gray','Gris Claro'),
 ('bamboo','Bamboo'), ('bamboo','Bambú'), ('bambu','Bambú'),
 ('wood','Madera'), ('wooden','Madera'),
 ('assorted','Surtido'), ('mixed','Surtido'), ('mix','Surtido'),
 ('pink','Rosado'), ('rosa','Rosado'),
 ('fuchsia','Fucsia'), ('fuschia','Fucsia'),
 ('cork','Corcho'),
 ('brown','Café'), ('brown','Cafe'), ('coffee','Café'), ('coffee','Cafe'),
 ('beige','Beige'),
 ('dark green','Verde Oscuro'),
 ('light green','Verde Claro'),
 ('neon yellow','Amarillo Neon'), ('neon orange','Naranja Neon'), ('neon green','Verde Neon'),
 ('frost blue','Azul Frost'), ('frosted blue','Azul Frost');

INSERT INTO dbo.PROFORMA_REFERENCE_DICTIONARY (SOURCE_TERM, REFERENCE_NAME)
SELECT s.SOURCE_TERM, s.REFERENCE_NAME
  FROM @seed s
 WHERE NOT EXISTS (SELECT 1 FROM dbo.PROFORMA_REFERENCE_DICTIONARY d
                    WHERE d.SOURCE_TERM = s.SOURCE_TERM AND d.REFERENCE_NAME = s.REFERENCE_NAME AND d.IS_ACTIVE = 1);

SELECT COUNT(*) AS TerminosActivos FROM dbo.PROFORMA_REFERENCE_DICTIONARY WHERE IS_ACTIVE = 1;
GO
