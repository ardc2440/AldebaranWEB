# Bitácora de pruebas – RQM Alerta de OC en Tránsito por Pedidos Anulados

Ambiente: desarrollo local (GML0999\SQLEXPRESS01, BD Aldebaran), sitio https://localhost:6001, usuario admin (empleado 3).
Datos: cliente 79872389 (DIAZ CARDENAS ANDRES RICARDO), referencia MU-496 Negro (REFERENCE_ID 43979) con OC en tránsito
0000001421 (llega 10/12/2026, 1.000) y 0000001513 (llega 15/01/2027, 1.000); BUCKING-B Negro (269) sin OC en tránsito.

## Precondiciones
- Scripts 11, 12 y 13 aplicados. Tipo de alarma 7 asignado a admin (3) y adiaz (27) en Alarmas por funcionario.
- Pruebas unitarias en verde (395: 391 OK + 4 omitidas, 28/11).

## Casos

| # | Tarea | Caso | Pasos | Resultado esperado | Ejec. 1 (2026-11-28) |
|---|---|---|---|---|---|
| A01 | A4 | Disminución | Pedido 0000088591 (300, entrega 20/02/2027) > Modificar a 200 con motivo | Alerta D: liberado 100, disponible 1.800, OC 1421 y 1513, empleado que modificó | OK: alerta 5, empleado 3, correo 9 s después |
| A02 | A4 | Cierre con pendiente | Pedido 0000088591 > Cerrar > aprobar la solicitud en Solicitudes operativas pendientes | Alerta X: liberado 200 (pendiente), disponible 2.000, 2 OC | OK: alerta 6, empleado 3; pedido Cerrado e inventario pedido en 0. Dato: el pedido se pasó a En proceso por SQL (sin existencias para trasladarlo) |
| A03 | A4 | Cancelación, regla de fecha y referencia sin tránsito | Pedido 0000088592 (MU-496 150 + BUCKING-B 10, entrega 20/12/2026) > Cancelar > aprobar | Alerta C solo con MU-496 y solo la OC 1421 (la 1513 llega después de la entrega) | OK: alerta 7, empleado 3, liberado 150, disponible 2.000, OC 1421; inventario pedido en 0 |
| A04 | A4 | Modificación sin disminución de referencias en tránsito | Pedido 0000088593: MU-496 50→60 y BUCKING-B 5→3 | Sin alerta | OK: 0 alertas; modificación registrada |
| A05 | A4 | Línea borrada | — | Alerta D por el pendiente de la línea | No aplica en pantalla: Modificar pedido no permite borrar líneas. Cubierto por pruebas unitarias (TransitOrderAlertRules) |
| A06 | A5 | Pestaña del Tablero y detalle | Tablero > Ordenes en tránsito afectadas por pedidos anulados > expandir | Pedido, cliente, entrega, referencias; detalle con liberado, disponible y OC | OK (captura A9-01) |
| A07 | A5 | Ocultar una y varias | Ocultar la alerta 4; marcar 1, 2 y 3 > Ocultar seleccionadas | Salen del Tablero; VISUALIZED_TRANSIT_ORDER_ALERTS por empleado | OK: 4 (19:26) y 1–3 (21:36) para el empleado 3. Ver O-A02 |
| A08 | A5 | Búsqueda | Buscar "Cierre" | Solo las alertas de cierre | OK |
| A09 | A6 | Consulta de Log | Consulta de Log > Log de inventarios > Visualización de alarmas > tipo OC en tránsito… | Alerta con pedido, cliente, tipo y visualizaciones | OK |
| A10 | A7 | Correo | Esperar el worker (1 min) | EMAIL_SENT_DATE y correo a los asignados (correo del usuario) | OK 28/11: con el NotificationProcessor en ejecución llegaron a ardc2440@gmail.com todos los correos encolados (alertas 1 a 7; confirmado por Andrés). Al principio no llegaban porque el procesador local estaba detenido |
| A11 | A8 | Enlace de la notificación de escritorio | Abrir /?alerta=oc-transito | Abre el Tablero en la pestaña de la alerta | OK tras compilar el [Parameter] de Index.razor.cs |
| A12 | A8 | Notificación de escritorio | Habilitar notificaciones y anular un pedido | Notificación del sistema operativo con la acción | OK 29/11 (Andrés, en su navegador): al disminuir el pedido llega "OC en tránsito afectadas por pedidos disminuidos" / "Se disminuyeron pedidos…"; el clic abre la pestaña del Tablero. Primera prueba con D-A03 |

## Defectos y observaciones

| Id | Tipo | Descripción | Estado |
|---|---|---|---|
| D-A01 | Defecto | Las alertas no guardaban el empleado que anuló el pedido (EMPLOYEE_ID nulo en las alertas 1–4). | Corregido 28/11: TransitOrderAlertBuilder toma el empleado del registro de cancelación, cierre o modificación (en el mismo SaveChanges o el más reciente del pedido). Re-probado OK (A01–A03) |
| D-A02 | Mejora descartada | El correo de la alerta no envía HookUrl: EMAIL_SENT_DATE significa encolado, no entregado; un fallo de SMTP no queda visible (los correos de pedidos, reservas y OC sí reportan estado). | No se implementa (decisión de Andrés, 28/11): la causa fue el NotificationProcessor detenido en el ambiente local |
| D-A03 | Defecto | Al disminuir un pedido, la notificación de escritorio decía "Se anularon pedidos…" y la columna del Tablero se llamaba "Anulación": no indicaban la acción realizada (reportado por Andrés en A12, 29/11). | Corregido 29/11: script 13 con una notificación por acción (cancelados, cerrados con pendiente, disminuidos; el título y el mensaje indican la acción), columna del Tablero y campo del log "Acción", texto del correo neutro (el detalle ya indica la acción por pedido). Re-probado OK 29/11 (A12); manual de usuario, capturas A9-01 a A9-03 y video actualizados |
| O-A01 | Observación (preexistente) | Solicitudes operativas pendientes no lista las solicitudes al abrir la página; aparecen al buscar. | Fuera del alcance; informar a Andrés |
| O-A02 | Observación (preexistente) | En el Tablero, SP_GET_AUTOMATIC_CUSTOMER_IN_PROCESS_MODIFICATIONS (Modificaciones de traslados a proceso automáticos) y la consulta de Pedidos vencidos superan el tiempo de espera y tumban el circuito de Blazor ("An unhandled exception…"). El SP usa una variable de tabla con UNION sobre todo el histórico. | Fuera del alcance; sugerencia: tabla temporal o filtro previo por visualizadas e índices; capturar la excepción por pestaña |

## Prueba de punta a punta (versión integrada con main, v7.0.0) — 29/11/2026

Rama main con el merge de RQM-OrdenesCompra_Proforma (68bd6d4) y la versión 7.0.0 (36d2253); 395 pruebas unitarias OK (Andrés). Un solo flujo encadena los tres requerimientos.

| Caso | Requerimiento | Paso | Resultado |
|------|---------------|------|-----------|
| E01 | General | Versión en el pie de página y en el inicio de sesión | OK: Aldebaran.Web v7.0.0 |
| E02 | Proformas | Cargar proforma > formato1.jpg (OCR) | OK: OC temporal 15 (NINGBO GECEN, FF2628006), aviso de lectura por OCR, L1 por revisar y L2 identificada |
| E03 | Proformas | Revisar OC temporal 15: encabezado (llegada 15/01/2027, DHL, Aéreo, importación E2E-2611, puerto NINGBO), confirmar L1, Verificar, Aprobar | OK: "Re-verificación sin alertas"; crea la OC 0000001515 (id 1527) Pendiente, MU-357 Azul 4.000 × 0,35 y VA-985 Negro 4.000 × 0,53, total 3.520, bodega Zona Franca; OC temporal Aprobada |
| E04 | Proformas | Gestionar Ordenes de Compra > 0000001515 > Referencias | OK: costo unitario y costo total por referencia (1.400 y 2.120) |
| E05 | Proformas | Cargar "PROFORMA 26G0910-1 v2.xlsx" con la OC 0000001513 ajustada | OK: OC temporal 16, versión 7, ajuste de la 0000001513; variaciones cantidad 1.000 → 1.200 y costo 3,98 → 3,95 |
| E06 | Proformas | Aplicar ajuste a la OC con motivo Cambio de cantidad | OK: OC 1.200 × 3,95 = 4.740; modificación 9526; versión Aprobada |
| E07 | Proformas | Consulta de Log > Log de órdenes > Modificación | OK: la modificación del 29/11 con Origen Proforma; las ediciones directas con Origen Manual |
| E08 | Alerta | Pedido 0000088594 (cliente 79872389, entrega 20/02/2027) con VA-985 Negro 1.000 y MU-357 Azul 2.000 | OK: en tránsito se ve la OC nueva (4.000 al 15/01/2027) |
| E09 | Alerta | Disminuir VA-985 a 400 (Cambio de cantidad) | OK: alerta 10 tipo D, empleado 3; liberado 600, disponible resultante 3.628 (28 + 4.000 − 400); OC 0000001515; correo encolado 07:53 |
| E10 | Alerta | Cancelar el pedido (Solicitud del cliente) y aprobar en Solicitudes operativas pendientes | OK: pedido Cancelado; alerta 11 tipo C: MU-357 liberado 2.000, disponible 8.690 (OC 0000001505 y 0000001515); VA-985 liberado 400, disponible 4.028; correo encolado 07:55 |
| E11 | Alerta | /?alerta=oc-transito | OK: abre la pestaña; columna Acción con Cancelación y Disminución; el detalle muestra la OC 0000001515 creada desde la proforma |
| E12 | Alerta | Notificaciones de escritorio | OK en BD: las 3 definiciones (cancelados, cerrados con pendiente, disminuidos) se validan cada 2 minutos; la notificación del sistema operativo ya la confirmó Andrés en A12 |
| E13 | Compras | SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES con EKCESS | OK: las mismas 7 OC de C03 |
| E14 | Compras | Reporte Referencias del proveedor, EKCESS con "Incluir compras a otros proveedores" | OK: igual al SP; "También comprada a" por referencia y la condición en el encabezado. Las OC nuevas no aparecen porque sus referencias solo están asociadas a su propio proveedor (comportamiento esperado) |
| E15 | Cierre | Borrar src/Aldebaran.Web/wwwroot/tmp-proforma-samples | OK (carpeta no versionada) |

Observación O-E01 (ambiente): en esta prueba las páginas tardaron entre 10 y 50 segundos en cargar (Revisar proforma ~50 s, agregar referencia al pedido ~30 s) mientras el equipo corría las pruebas de Holos en paralelo. No se registraron errores en log.logs. Medir en producción después del despliegue; si se repite, revisar las consultas de carga de esas páginas.

## Versión 7.2.1: ocultar varias alarmas a la vez — 18/12/2026

Solicitud del usuario: ocultar varias alarmas en una sola operación, como en las demás pestañas del Tablero. Causa: el botón de la fila solo ocultaba su propia fila aunque hubiera otras marcadas, y al refrescar el Tablero las casillas se veían desmarcadas (las vistas se comparaban por valor y no por identificador). Cambio solo en la aplicación web; sin scripts de base de datos.

Ambiente: desarrollo local, BD Aldebaran, usuario temporal con las 11 alertas pendientes (2 páginas).

| Caso | Paso | Resultado |
|------|------|-----------|
| M01 | Marcar filas 1 y 3 de la página 1 y la fila de la página 2; cambiar de página | OK: se conservan las 3 marcadas |
| M02 | Refrescar con alarmas marcadas | OK: siguen marcadas en ambas páginas |
| M03 | Casilla del encabezado | OK: marca y desmarca solo la página visible; indica selección parcial |
| M04 | Botón de una fila con 3 marcadas > No | OK: pregunta por las 3 y no cambia nada |
| M05 | Botón de una fila con 3 marcadas > Sí | OK: salen las 3 (11 → 8) |
| M06 | Botón de una fila sin marcadas | OK: sale solo esa (8 → 7) |
| M07 | Marcar una y usar el botón de otra fila | OK: pregunta por las 2 (incluye la de la fila) |
| M08 | Marcar toda la página > Ocultar seleccionadas | OK: salen las 7 |
| M09 | BD | OK: 11 registros en VISUALIZED_TRANSIT_ORDER_ALERTS solo para el usuario de prueba; los demás funcionarios sin cambios |
| M10 | Regresión | OK: 458 pruebas unitarias; abren sin errores 69 pantallas del menú y las 14 pestañas del Tablero, sin errores en el log del servidor |

Observación O-M01 (ambiente): al inicio, las consultas superaron los 30 s por falta de memoria del equipo (SQL Server en espera de memoria, RESOURCE_SEMAPHORE) con las pruebas de Holos en paralelo. Con memoria libre respondieron normal.

### Corrección de la 7.2.1 — 19/12/2026

Por solicitud de Andrés la pestaña queda igual a las demás vistas del Tablero (referencia: Ordenes de compra modificadas con pedido afectado): sin botón general, botón "Ocultar Alarma" en cada registro que oculta todas las seleccionadas de cualquier página (o solo la suya si no hay selección), filtros por columna, mismo mensaje de confirmación, y la selección se limpia al refrescar o buscar. Reemplaza lo descrito en M02, M07 y M08.

Además, el administrador ve todas las alertas que no ha ocultado sin necesitar la asignación en Alarmas por funcionario: en producción la pestaña salía vacía para admin. Los demás usuarios siguen necesitando la asignación, que también define quién recibe el correo. Sin scripts de base de datos.

| Caso | Paso | Resultado |
|------|------|-----------|
| N01 | Usuario Administrador sin la alarma asignada, antes del cambio | Reproducido: pestaña vacía con 11 alertas en la BD |
| N02 | El mismo usuario después del cambio | OK: ve las 11 |
| N03 | Marcar 2 filas en la página 1 y 1 en la página 2; clic en el botón de una fila no marcada > No | OK: no cambia nada |
| N04 | Lo mismo > Si | OK: salen las 3 marcadas y queda la fila del botón (11 → 8) |
| N05 | Sin marcar, botón de una fila | OK: sale solo esa |
| N06 | Encabezado marca la página, desmarcar 2, marcar la de la página 2, botón de una fila > Si | OK: salen las 9 marcadas y quedan las 2 desmarcadas |
| N07 | Buscar, desplegar el detalle, refrescar | OK: filtra, muestra liberado y OC, y limpia la selección |
| N08 | Regresión: pruebas automáticas y recorrido de la aplicación | OK: 456 pruebas, 69 pantallas y 14 pestañas del tablero sin errores |
