# RQM Órdenes de Compra desde Proformas – Plan de trabajo Etapa 2 (Proformas)

Rama: RQM-OrdenesCompra_Proforma · Etapa 1 (costos en la OC, T1–T8) cerrada.

## Decisiones
- Lectura 100 % local, sin servicios externos: NPOI (xls/xlsx), OpenXML (docx), PdfPig (PDF con texto),
  Tesseract + ImageSharp (JPG/escaneados). Validado con prototipo (23 de 26 líneas leídas; digitales 21 de 21).
- Archivos de proforma en una subcarpeta de AppSettings:ImageRepositoryPath (no en la BD).
- Sin diccionario de encabezados: código PROMOS por patrón, cantidad × precio = valor, etiquetas de encabezado en código.
- Diccionario de colores administrable que aprende de las asociaciones del usuario.
- La referencia debe cruzar completa (artículo + color); si no, Por revisar.
- Costo unitario con 4 decimales. Al consolidar referencias repetidas (costo promediado) se informa la diferencia
  frente a la proforma y su causa; el aprobador decide si ajusta el costo.
- Líneas sin código PROMOS (empaques, cargos) quedan Por revisar: el usuario decide cómo afectan la OC.
- Antes de convertir: re-verificación completa. Toda alerta debe quedar solucionada; lo leído y corregido es
  exactamente lo que se copia a la nueva OC.

## Tareas
| T | Tarea | Prueba |
|---|---|---|
| T9 | BD: OC Temporal (encabezado y detalle con estado de línea, valores leídos y nota), diccionario de colores, roles Cargar proformas y Aprobar órdenes de compra temporales; scripts y reversa | Scripts re-ejecutables |
| T10 | Subcarpeta de proformas en ImageRepositoryPath: guardar y abrir el archivo | Archivo guardado y descargable |
| T11 | Lectores locales y modelo común de documento | Pruebas unitarias con las 6 muestras |
| T12 | Intérprete: encabezado, triple cantidad × precio = valor, colores, multicolor, consolidación con aviso de diferencia | Pruebas por regla |
| T13 | Validación contra BD: Identificada / Por revisar / No encontrada / Bloqueada | Pruebas por estado |
| T14 | Pantalla Cargar proforma y resultado del cargue con alertas | Cargue de las 6 muestras |
| T15 | Revisión lado a lado: editar líneas, resolver alertas, guardar color en el diccionario | Corrige y aprende |
| T16 | Administración del diccionario de colores | CRUD |
| T17 | Re-verificación y Aprobar (OC real Pendiente igual a la temporal) / Descartar | Sin alertas abiertas no hay aprobación |
| T18 | Consulta de OC Temporales con log y Track | Filtros y log |
| T19 | Modificación de OC que viene de proforma: perfil especial, motivo y log | Sin perfil no modifica |
| T20 | Pruebas integrales, manuales funcional y técnico, paquete de despliegue | Revisión de Andrés |
