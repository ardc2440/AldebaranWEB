# RQM Órdenes de Compra desde Proformas – Plan de trabajo Etapa 2 (Proformas)

Rama: RQM-OrdenesCompra_Proforma · Etapa 1 (costos en la OC, T1–T8) cerrada.

## Decisiones
- Lectura 100 % local, sin servicios externos: NPOI (xls/xlsx), OpenXML (docx), PdfPig (PDF con texto),
  Tesseract + ImageSharp (JPG/escaneados). Validado con prototipo (23 de 26 líneas leídas; digitales 21 de 21).
- Archivos de proforma en una subcarpeta de AppSettings:ImageRepositoryPath (no en la BD).
- Sin diccionario de encabezados: código PROMOS por patrón, cantidad × precio = valor, etiquetas de encabezado en código.
- Diccionario de colores administrable que aprende de las asociaciones del usuario.
- La referencia debe cruzar completa (artículo + color); si no, Por revisar.
- Costo unitario guardado con 8 decimales (se muestra redondeado a 4; cálculos y validaciones con el valor completo).
  Al consolidar referencias repetidas el costo promediado conserva la precisión; si aún así el total difiere del de la
  proforma se informa la diferencia y su causa, y el aprobador decide.
- Líneas sin código PROMOS (empaques, cargos) quedan Por revisar: el usuario decide cómo afectan la OC.
- Proforma única: una proforma (proveedor + número) solo se carga una vez; una OC temporal descartada libera el número.
- Dos totales: el total leído de la proforma (se conserva tal cual, puede traer errores del proveedor) y el total
  calculado de la OC temporal (Σ cantidad × costo + costos adicionales). Si difieren se alerta; el aprobador corrige
  las líneas o acepta la diferencia.
- Ajustes manuales: todo dato que el usuario cambie frente a lo leído (encabezado y líneas) queda marcado como
  modificado por el usuario, con el valor leído original; las líneas agregadas a mano quedan marcadas como tales.
  Auditoría en el Track del sistema (Consulta de Log > Track por entidad).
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
| T15a | Consulta Proformas cargadas (Ordenes de Compra > Proformas cargadas): filtros, archivo, estado, líneas por estado, totales; Cargar proforma en diálogo (adelantado de T18 a pedido de Andrés, 26/11) | Lista y filtros |
| T15b | Revisión lado a lado: documento (PDF/JPG embebido, Excel/Word abrir original), pestaña "Como se leyó" con filas usadas numeradas e ignoradas en gris (SOURCE_ROWS), selección línea ↔ fila, encabezado leído vs vigente; editar líneas, resolver alertas, guardar color en el diccionario | Corrige, aprende y detecta filas ignoradas |
| T16 | Administración del diccionario de colores | CRUD |
| T17 | Re-verificación y Aprobar (OC real Pendiente igual a la temporal) / Descartar | Sin alertas abiertas no hay aprobación |
| T18 | Log y Track en la consulta de proformas cargadas (la consulta se adelantó en T15a) | Log |
| T19 | Modificación de OC que viene de proforma: perfil especial, motivo y log | Sin perfil no modifica |

## Control de cambios 001 (aprobado 2026-11-26): ajuste de OC en tránsito desde proforma modificada
Estimado en 6,5 días: Arquitecto 0,5 (2,5 %), Funcional 0,5 (2,5 %), Desarrollador 4,5 (22,5 %), Pruebas 1,0 (5 %).
Si se carga una proforma (mismo proveedor y número) cuya OC sigue en tránsito, se trata como ajuste: se compara con la
OC, se señalan las variaciones (referencias agregadas o retiradas, cantidades, costos, costos adicionales), se
resuelven, se aprueban y se aplican a la OC existente por el flujo actual de modificación. Cada versión queda trazada.

| T | Tarea | Prueba |
|---|---|---|
| T20 | BD: versiones de la proforma por OC y variaciones; reglas de estados de la OC que admiten ajuste | Scripts re-ejecutables |
| T21 | Motor de comparación OC ↔ proforma (agregadas, retiradas, cantidad, costo, costos adicionales) | Pruebas unitarias |
| T22 | Pantalla de variaciones con la proforma al lado y resolución de alertas | Detecta y muestra cada tipo de variación |
| T23 | Aprobación y aplicación a la OC por el flujo de modificación (motivo, pedidos afectados, alarmas, log, Track) | La OC queda igual a la proforma ajustada; regresión del flujo de modificación |
| T24 | Historial de versiones y ajustes de la OC | Consulta con archivo, variaciones y aprobador |
| Diseño CC001 | Ajustable solo si la OC está Pendiente (en tránsito; confirmado por Andrés 27/11). Un solo cargue pendiente por proforma; al cargar de nuevo una proforma convertida en OC Pendiente se crea la versión n+1 ligada a la OC (ADJUSTS_PURCHASE_ORDER_ID, VERSION_NUMBER) con transporte y fechas de la OC. OC confirmada, cancelada o con ajuste en aprobación: rechazo con motivo. Aplicar ajuste usa PurchaseOrderService.UpdateAsync (motivo, pedidos afectados, tolerancias, notificación, log, Track) y registra las variaciones (TEMPORARY_PURCHASE_ORDER_VARIATIONS). Script 10 | Hecho 27/11, pendiente prueba |
| T25 | Pruebas integrales (etapa 2 + control de cambios), manuales funcional y técnico, paquete de despliegue | Revisión de Andrés |
