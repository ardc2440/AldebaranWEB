# RQM Alerta de OC en Tránsito por Pedidos Anulados – Plan de trabajo

Rama: RQM-OrdenesCompra_Proforma (el RQM agrupa las 3 propuestas aprobadas del 19-nov). Estimación: 45 h.
Criterios: los de Aldebaran.Web (Clean Architecture, tareas pequeñas implementar → probar → OK, regresión acumulada, UTF-8 sin BOM + CRLF, scripts re-ejecutables con reversa, bitácora de pruebas).

## Hallazgos del código (2026-11-27)
- Tablero: `Pages/Index.razor` con una pestaña por alarma, visible por rol (`SetPermissions`). Patrón más cercano: **Órdenes de compra modificadas con pedido afectado** (`purchase_order_transit_alarms` + `visualized_purchase_order_transit_alarms`, `DashBoardService.GetAllTransitAlarmAsync`, ocultar = registrar visualización).
- Alarmas por funcionario: `alarm_types` (1 Orden, 2 Pedido, 3 Reserva, 4–6 inventario) + `users_alarm_type` (VISUALIZE, DEACTIVATES), página `EmployeeAlarmsPages`.
- Pedidos: estados P = 1 Pendiente, 2 En Proceso, 3 Parcialmente Atendido, 4 Totalmente Atendido, 5 Cerrado, 6 Cancelado. Los triggers de EF (`DataAccess/Core/Triggers/Orders`) ya ajustan inventario al cancelar, cerrar, modificar y borrar líneas: es el punto único que cubre todos los flujos (pantalla, solicitudes aprobadas).
- Notificación de escritorio: `notification_definitions` (consulta de validación + roles en `notification_definition_roles`), `NotificationWorker` cada minuto, `NotificationHook` + `wwwroot/js/notifications.js`.
- Correo: el empleado no tiene correo propio; se usa el de su usuario (AspNetUsers.Email). Plantillas en `notification_templates`.
- OC: estados O = 1 Pendiente, 2 Confirmada, 3 Cancelada, 4 Ajuste en aprobación.

## Diseño propuesto
- **Tablas** (script A1): `TRANSIT_ORDER_ALERTS` (pedido, tipo C cancelación / X cierre / D disminución, fecha, empleado que anuló), `TRANSIT_ORDER_ALERT_DETAILS` (referencia, cantidad liberada, disponible resultante), `TRANSIT_ORDER_ALERT_PURCHASE_ORDERS` (foto de cada OC en tránsito de la referencia: OC, proveedor, fecha de solicitud, fecha estimada, cantidad), `VISUALIZED_TRANSIT_ORDER_ALERTS` (quién y cuándo la vio).
- **Tipo de alarma** 7 en `alarm_types` para asignar funcionarios; **rol** de consulta para la pestaña del Tablero; nombres para el Track.
- **Detección** en triggers de EF (misma transacción que la anulación): cancelación (estado 6), cierre (estado 5, cantidad pendiente = solicitada − entregada) y disminución de cantidad o línea borrada. Solo genera alerta si la referencia tiene OC en tránsito. Cálculo en reglas puras con pruebas unitarias.
- **Tablero**: pestaña "Órdenes en tránsito afectadas por pedidos anulados" con detalle (referencias, OC en tránsito, disponible resultante) y ocultar = visualización registrada; consulta en Consulta de Log > Visualización de alarmas.
- **Correo** a los funcionarios asignados (correo de su usuario), con la misma información.
- **Escritorio**: nueva `notification_definition` ligada al rol; al hacer clic abre el Tablero en la pestaña de la alarma.

## Decisiones (Andrés, 2026-11-27)
1. OC en tránsito = solo estado **Pendiente** (aún no ha llegado). "Ajuste en aprobación" ya llegó incompleta: no aplica.
2. Correo: a los funcionarios asignados a la alarma, en el correo de su **usuario** de Aldebaran (AspNetUsers.Email).
3. Lógica inversa a la alarma de OC modificada con pedido afectado (SP_CUSTOMER_ORDERS_AFFECTED_BY_PURCHASE_ORDER_UPDATE), aplicada a cancelación, **cierre** y disminución: solo cuentan las OC Pendientes que llegan **en o antes de la fecha estimada de entrega del pedido** (las que lo respaldaban), y lo liberado es el **pendiente por atender** = solicitado − en proceso − entregado (en una disminución, la reducción sin pasar de ese pendiente).

## Tareas
| # | Tarea | Estado |
|---|---|---|
| A1 | Script de base de datos (tablas, tipo de alarma, rol, Track) + reversa | Hecho: script 11 aplicado en desarrollo (tipo de alarma 7) |
| A2 | Entidades y configuración EF (repositorio en A5) | Hecho, compila |
| A3 | Reglas de cálculo (cantidad liberada, disponible resultante) + pruebas unitarias | Hecho: TransitOrderAlertRules, 14 casos |
| A4 | Detección en triggers de pedidos (cancelar, cerrar, disminuir, borrar línea) | Hecho, pendiente prueba en pantalla: TransitAlertFromOrderAnnulled y TransitAlertFromOrderDetailDecreased (BeforeSave, misma transacción; disponible con valores guardados) |
| A5 | Pestaña del Tablero + detalle + ocultar | Hecho, pendiente prueba en pantalla: TransitOrderAlertNotifications (rol de consulta + asignado al tipo de alarma), detalle por referencia con las OC, ocultar una o varias; Index.razor(.cs) pasados de ISO-8859 a UTF-8 |
| A6 | Alarmas por funcionario y consulta de visualizaciones | Hecho: el tipo de alarma aparece solo en Alarmas por funcionario; script 12 agrega TRANSIT_ORDER_ALERT a Consulta de Log > Log de inventarios > Visualización de alarmas |
| A7 | Correo a los funcionarios asignados | Hecho, pendiente prueba: TransitOrderAlertEmailWorker (cada minuto) envía las alertas nuevas al correo del usuario de los asignados con la plantilla TransitOrderAlert:Created (script 13) y marca EMAIL_SENT_DATE |
| A8 | Notificación de escritorio con clic al detalle | Hecho, pendiente prueba: notification_definition (script 13, rol de consulta, cada 2 min); el clic abre /?alerta=oc-transito en la pestaña de la alerta |
| A9 | Pruebas integrales, regresión de pedidos, manuales, despliegue y videos | En curso 28/11: pruebas en pantalla y regresión OK (bitácora A01–A12), D-A01 corregido, manuales funcional y técnico con capturas, LEEME con scripts 11–13. Pendiente: correo con el NotificationProcessor arriba, notificación de escritorio (Andrés), decisión sobre D-A02 y video |
