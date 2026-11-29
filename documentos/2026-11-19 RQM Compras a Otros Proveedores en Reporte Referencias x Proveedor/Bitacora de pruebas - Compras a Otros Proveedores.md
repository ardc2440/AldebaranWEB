# Bitácora de pruebas – RQM Compras a Otros Proveedores en Reporte Referencias x Proveedor (Opción B)

Ambiente: desarrollo local (GML0999\SQLEXPRESS01, BD Aldebaran), sitio https://localhost:6001, usuario admin.
Datos: EKCESS LIMITED (89, código 683): HO-77 Negro, Azul y Rojo con 7 OC a otros 2 proveedores (2024–2026).
LET RIGHT - CHINA ARTS INTERNATIONAL EXHIBITION (189, código 569): VA-71 y VA-113 con 10 OC, 3 de ellas Pendientes.
Valores esperados: EXEC dbo.SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES @ProviderId = 89 / 189.

## Precondiciones
- Script 14 aplicado. Pruebas unitarias en verde (395: 391 OK + 4 omitidas, 28/11).

## Casos

| # | Tarea | Caso | Pasos | Resultado esperado | Ejec. 1 (2026-11-28) |
|---|---|---|---|---|---|
| C01 | C1 | SP contra consulta directa | Script de pruebas del 14 | Sin el mismo proveedor ni OC canceladas; recibida solo en confirmadas; conteos y sumas iguales | OK (C1: dev 13.295 filas, 3.816 pares) |
| C02 | C3 | Regresión: sin la opción | Proveedor EKCESS, opción desmarcada | Reporte igual al actual, sin "También comprada a" | OK |
| C03 | C4 | Con la opción, sin rango | EKCESS > Incluir compras a otros proveedores | Negro: NINGBO + TOP ULTIMATE (5 OC); Azul: NINGBO (1); Rojo: NINGBO (1); resumen "Compras a otros proveedores: Sí" | OK: 7 OC idénticas al SP |
| C04 | C3/C4 | Solo fecha Desde | Desde 31/12/2025 | Solo la OC 0000001088 (27/03/2026); resumen "Sí (desde 31/12/2025)" | OK |
| C05 | C3/C4 | Rango cerrado | 01/01/2025 – 31/12/2025 | Negro: 908 y 597; Rojo: 597; Azul sin compras | OK; resumen "Sí (01/01/2025 - 31/12/2025)" |
| C06 | C3 | Rango inválido | Desde 31/12/2025 y Hasta 01/01/2025 | No se acepta | OK: el selector Hasta tiene mínimo = Desde y no toma la fecha; validación adicional en el filtro |
| C07 | C4 | OC Pendientes | LET RIGHT con la opción | Pendiente con recibida vacía; confirmadas con recibida | OK: 10 OC idénticas al SP (0000001500 y 0000001434 Pendientes sin recibida) |
| C08 | C5 | Excel | Exportar con el rango 2025 | Columnas actuales al inicio; una fila por OC; referencia sin compras con columnas de OC vacías | OK: 4 filas (Azul vacía, Negro 908 y 597, Rojo 597); columnas Código proveedor OC, Proveedor OC, Número OC, Fecha OC, Cantidad solicitada, Cantidad recibida, Estado OC |
| C09 | C4 | PDF | Acciones > Guardar PDF con el rango 2025 | Mismo contenido; tabla anidada; saltos de página correctos | OK: 2 páginas horizontales; el bloque de Rojo pasa completo a la página 2 con encabezado del proveedor (captura C6-03) |
| C10 | C4 | Imprimir | Acciones > Imprimir | Misma vista que pantalla con print.css | OK 29/11 (Andrés): Acciones > Imprimir con referencias [VA-196] Abanico (proveedores BND LTD y PROMOFACTORY) en los 3 casos: sin la opción (igual al actual), con la opción sin rango ("También comprada a" y tabla de OC) y con rango 01/01/2025 – 31/12/2025 (condición en el encabezado) |

## Defectos y observaciones
Sin defectos. Observación: el menú de Acciones queda pegado al borde derecho en pantallas angostas (comportamiento existente del reporte).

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
