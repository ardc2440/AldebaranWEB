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
