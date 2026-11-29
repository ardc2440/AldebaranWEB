# Bitácora de pruebas – RQM Órdenes de Compra desde Proformas

Ambiente: desarrollo local (GML0999\SQLEXPRESS01, BD Aldebaran), sitio https://localhost:6001, usuario admin.
Uso: se ejecuta completa (regresión acumulada) al cierre del requerimiento. Cada ejecución agrega su columna de resultado.

## Precondiciones
- Scripts 01–06 de scripts\RQM Ordenes de Compra desde Proforma\Despliegue aplicados.
- Pruebas unitarias (Aldebaran.Application.Services.Tests) en verde, incluidas las de OCR (solo Windows).

## Casos

| # | Tarea | Caso | Pasos | Resultado esperado | Ejec. 1 (2026-11-26) |
|---|---|---|---|---|---|
| P01 | T4 | Costo obligatorio | Nueva OC > Nueva referencia con costo 0 > Guardar | "Costo unitario es requerido y debe ser mayor a cero"; no agrega la referencia | OK |
| P02 | T4 | Costo con más de 4 decimales | Costo 0,29123, cantidad 1.000 > Guardar | Se acepta; se ve 0,2912; BD UNIT_COST = 0,29123; total 291,23 | OK 26/11 (OC 0000001512: BD 0,29123000, total 291,2300) |
| P03 | T4/T6 | Grilla de crear OC | Costo 0,2912, cantidad 1.000 | Columnas Costo unitario 0,2912 y Costo total 291,2000; Total al pie 291,2000 | OK |
| P04 | T3 | Total guardado al crear | Guardar la OC (0000001511) | TOTAL_VALUE = 291,2 y UNIT_COST = 0,2912 en BD; ADDITIONAL_COST = 0 | OK |
| P05 | T5 | Editar costo y cantidad | Editar OC > referencia: cantidad 2.000, costo 0,35 > Guardar con motivo | Grilla 700,0000; BD TOTAL_VALUE = 700, UNIT_COST = 0,35 | OK |
| P06 | T2 | Track | Consulta de Log > Track de la OC y su detalle | Registros con UnitCost y TotalValue (nombres "Costo unitario", "Valor total") | OK |
| P07 | T5 | OC antigua sin costos (editar) | Editar OC 0000001510 sin cambios > Guardar | "Todas las referencias deben tener un costo unitario mayor a cero"; no guarda | OK |
| P08 | T6 | OC antigua sin costos (confirmar) | Confirmar OC 0000001510 con datos completos | "Todas las referencias deben tener un costo unitario mayor a cero. Para registrarlo, debe ingresar a modificar la orden…" | OK |
| P09 | T6 | Grilla de confirmar | Confirmar OC 0000001511 | Columnas Costo unitario y Costo total; Total al pie 700,0000 | OK |
| P10 | T3 | Solicitud de aprobación de ajustes | Confirmar con recibido 1.800 de 2.000 > solicitar aprobación | Estado "Solicitando aprobación"; costo y total sin cambio (0,35 / 700) | OK |
| P11 | T3 | Aprobación del ajuste | Tablero > Aprobación de ajustes > Confirmar con motivo | OC Confirmada; costo y total sin cambio | OK |
| P12 | T6 | Consulta de OC | Órdenes de compra | Columna Valor total 700,0000 | OK |
| P13 | T6 | Pestaña Referencias | Expandir la OC | Costo unitario 0,3500, Costo total 700,0000, Total 700,0000 | OK |
| P14 | T7 | Reporte (pantalla) | Reportes > Proveedores > Órdenes de compra, filtro 0000001511 | Valor total 700,0000 en el encabezado; Costo unitario 0,3500 y Costo total 700,0000 por referencia | OK (ver O01) |
| P15 | T7 | Reporte PDF e impresión | Acciones > PDF / Imprimir | Mismos datos; nombre de la referencia legible | OK 26/11 (Andrés, OC 0000001512; capturas en "Capturas manual\P15-*") |
| P16 | T9 | Parámetros de proformas | Administración > Proformas > Parámetros: Bodega Local > Guardar; volver a Zona Franca | SYSTEM_PARAMETERS = 1 y luego 2; registro en Track | OK |
| P17 | T10 | Archivos de proforma protegidos | /externalimages/Proformas/… sin sesión | 404; solo se descarga por /proforma-files con rol | OK 26/11: /proforma-files/{archivo} 200 (PDF guardado); /externalimages/Proformas/{archivo} 404; ruta con ..%2F 404 |
| P19 | O01 | Agrupación visual del costo | Reporte, consulta, crear/editar/confirmar OC | Grupo "Costo de la orden (cantidad solicitada × costo unitario)" con las 3 columnas; reporte con Valor referencias, Costos adicionales y Valor total OC; recibida aparte ("-" si no está confirmada) | OK 26/11 (OC 0000001512). Por bug de anchos de Radzen 4.34 con columnas agrupadas, en grillas el grupo se reemplazó por 3 columnas resaltadas (140px) y totales bajo la grilla; reporte conserva el grupo |
| P18 | T11–T12 | Lectura e interpretación | Pruebas unitarias con las 6 muestras | Encabezado y líneas según "Prototipo lectura local de proformas - Resultados.md" | OK (Linux y Windows: 261 pruebas OK el 26/11, incluida la imagen con OCR) |
| P20 | T13 | Validación de líneas contra Aldebaran | Pruebas unitarias ProformaValidationTests (30 casos) | Identificada (artículo + color por nombre, diccionario, frase más larga, error de escritura); Por revisar (sin código, color no hallado o ambiguo, cantidad no entera, costo negativo, más de 8 decimales, bonificación en referencia sin costo, valor calculado); No encontrada; Bloqueada (artículo o referencia inactivos, referencia no asociada al proveedor); estado más grave prevalece; consolidación con promedio ponderado (diferencia por redondeo < 0,01 aceptada con nota; mayor queda Por revisar); bonificación en referencia con costo se suma y prorratea; alertas de encabezado (proveedor, número, fecha, duplicada, total = Σ cantidad × costo + costos adicionales ≥ 0) | OK 26/11 (288 pruebas). En pantalla se verifica en T14 con las 6 muestras |
| P21 | T14 | Cargar proforma | Gestionar Ordenes de Compra > Cargar proforma con las 6 muestras y BND.pdf de nuevo | Se crea la OC temporal con encabezado (vigente y leído), líneas, estados y alertas; duplicada no crea otra | OK 26/11: OC temporales 1–6. BND.pdf 1 por revisar (VA-1302 LIGHT GRAY); 26G0910-1.xlsx 1 identificada; 2026CMP0914LE.docx 4 identificadas (multicolor separada); 2026CMP1116LE.docx 1 identificada; PROL2610.xls 11 identificadas y 5 por revisar (consolidación con bonificación de 1.500 en ML-367, cajas sin código, colores no hallados); formato1.jpg 1 identificada y 1 por revisar (valor calculado), sin número ni total (número corregido luego en la regla "NO.:"). BND.pdf otra vez: aviso de duplicada, no crea OC. Totales leído = calculado en las 5 con total |
| P22 | T15a | Proformas cargadas | Ordenes de Compra > Proformas cargadas: filtros Estado (Pendientes por defecto, Aprobadas, Descartadas, Todas) y fechas de cargue; filtros por columna (proveedor, proforma, cargada por); botón Cargar proforma (diálogo) refresca la lista | Lista las OC temporales 1–6 con proveedor, proforma, archivo (abre el original), cargada por, estado, líneas identificadas / con alerta, total leído y calculado | OK 27/11: lista las 6 OC temporales con sus datos; carga desde el diálogo con aviso de duplicada (BND.pdf). Ajuste: título no se repite en el diálogo. 304 pruebas OK |
| P23 | T15b | Revisión lado a lado | Proformas cargadas > Revisar OC temporal 5 (PROL2610): pestaña Como se leyó, editar L3, excluir L14, costos adicionales | Filas usadas con L# y color de estado, ignoradas en gris; L3 con referencia elegida queda Identificada ✎; L14 Excluida baja el total; costos adicionales 112,50 igualan el total leído | OK 27/11: 57 filas, 16 con línea, 41 en gris; L3 ML-345 → Silver Identificada (IS_USER_MODIFIED=1, Track); diccionario no guardado al desmarcar; L14 Excluida (18.145,45, diferencia 112,50); costos adicionales 112,50 → total 18.257,95 = leído. Observación: en OC cargadas antes del script 08 la fila de la bonificación consolidada (ML-367) sale en gris (pareo por texto); en cargas nuevas se usan SOURCE_ROWS. Ajustes: etiqueta de la referencia, término propuesto de una palabra, ancho de la columna Alerta |
| P24 | T17 | Verificar, aprobar y descartar | Revisar OC temporal 5 > Verificar; OC temporal 2 (encabezado completo) > Verificar > Aprobar; OC temporal 6 > Descartar con motivo | 5: lista pendientes y no aprueba; 2: crea la OC igual a la temporal y queda Aprobada con enlace; 6: Descartada con motivo, sin botones de edición | OK 27/11: 5 con 6 pendientes (fecha esperada, transportadora, método, L4, L15, L16). 2 → OC 0000001513 (ID 1525): proveedor 129, proforma 26G0910, fechas, transportadora 1, método 14, puerto NINGBO, ref 43979, bodega 2, 1.000 × 3,98 = 3.980; temporal A con PURCHASE_ORDER_ID 1525, cerrada por empleado 3. 6 → D con motivo. Observación: al re-verificar, la nota de la línea sin referencia pasa a "Seleccione la referencia de Aldebaran" |
| P25 | T16 | Diccionario de colores | Administración > Proformas > Diccionario de colores: crear "Light GRÁY" → "Gris"; repetirla | Se guarda normalizado; el duplicado se rechaza | OK 27/11: ID 60 "light gray" → "Gris"; duplicado: "Ya existe la equivalencia" |
| P26 | T18 | Historial de cambios | Revisar OC temporal 5 > Historial de cambios | Track de la OC temporal y sus líneas con detalle | Corregido 27/11: la consulta comparaba ENTITY_KEY (text) y fallaba; ahora usa ENTITY_KEY_HASH (8 movimientos de la OC y 22 de líneas para la 5). Re-probado OK en P32 |
| P27 | T19 | OC desde proforma: perfil especial | Usuario pruebaT19 (Consulta y Modificación de OC, sin el perfil): ✎ y URL de la OC 0000001513; ✎ de la 0000001512; luego con el perfil | Sin perfil: aviso y No autorizado; OC manual: edita; con perfil: edita la de proforma | OK 27/11: aviso en la grilla y /unauthorized por URL; 0000001512 abre la edición; con el rol "Modificación de órdenes de compra desde proforma" abre la 0000001513. Usuario de prueba con empleado "Usuario prueba T19 (proformas)" |
| P28 | T20–T22 | Cargar proforma modificada como ajuste | Cargar "PROFORMA 26G0910-1 v2.xlsx" (1.200 × 3,95 = 4.740; OC 0000001513 Pendiente) | Crea la versión 2 ligada a la OC con transporte y fechas de la OC; Proformas cargadas muestra "v2 · ajuste de OC 0000001513"; la revisión muestra las variaciones (cantidad 1.000→1.200, costo 3,98→3,95) | OK 27/11: OC temporal 7, versión 2, ajuste de la OC 0000001513 en tránsito; variaciones cantidad 1.000→1.200 y costo 3,98→3,95 |
| P29 | T23 | Aplicar ajuste | Revisar versión 2 > Aplicar ajuste a la OC > motivo | La OC 0000001513 queda con 1.200 × 3,95 por el flujo de modificación (motivo, pedidos afectados, log, Track); la versión queda Aprobada y se registran las variaciones | OK 27/11 (2.º intento): primer intento falló al cerrar la versión (transacción anidada) y dejó la OC ajustada con la versión pendiente; corregido y ahora atómico (UpdateFromProformaAsync). OC 1.200 × 3,95, versión 7 Aprobada, variaciones Q y C registradas, modificación 9524 enlazada |
| P30 | T20 | Ajuste no admitido | Cargar de nuevo la proforma de una OC confirmada o con una versión pendiente | Rechazo con el motivo (OC confirmada / pendiente de revisión) | OK 27/11: recargar la v2 con la OC pendiente creó la v3 (OC temporal 8, sin variaciones); recargarla otra vez: "La proforma ya está cargada y pendiente de revisión (OC temporal N° 8)". OC confirmada cubierta por pruebas unitarias |
| P31 | T24 | Versiones de la proforma | Revisar cualquiera de las versiones > Versiones de la proforma de la orden de compra | Lista carga inicial y ajustes con archivo, estado, fechas y variaciones | OK 27/11: lista versión 1 (carga inicial, OC temporal 2) y versión 2 (ajuste, OC temporal 7) con archivo, fechas, estado y variaciones |
| P32 | T18 | Historial de cambios (re-prueba de P26) | Revisar OC temporal 5 > Historial de cambios | Movimientos de la OC temporal y sus líneas | OK 27/11: historial de la OC temporal 5 con movimientos de la OC y sus líneas (cierra P26) |
| P33 | CC001 | Origen de la modificación de la OC | Consulta de Log > Log de órdenes, OC 0000001513 | Columna Origen: Manual (edición directa) / Proforma (ajuste desde proforma, con enlace a la versión) | OK 27/11: 9523 (edición manual) Manual, 9524 (ajuste v2) Proforma. La 9522 sale Manual: es del intento fallido de P29, anterior al cambio atómico |
| P34 | T24b | PDF escaneado (OCR) | Cargar "formato1 escaneado.pdf" y "BND escaneado.pdf" | Se lee por OCR, aviso de lectura por OCR y mismas reglas que imagen | OK 27/11: OC temporal 9 (MU-357 y VA-985, igual que el JPG; sin total leído) y 10 (VA-1302 2.000 × 1,60 = 3.200, total leído; número de proforma no leído por OCR; línea Bloqueada por maestro, como en el PDF con texto) |
| P35 | CC001 | Proforma sin cambios frente a la OC | Descartar la v3 vacía (OC temporal 8) y recargar "PROFORMA 26G0910-1 v2.xlsx" con la OC 0000001513 ya ajustada | No se crea la versión: "La proforma no cambia la orden de compra 0000001513: no hay nada que ajustar" | OK 27/11: OC temporal 8 descartada con motivo; la recarga se rechazó con el mensaje |

## Corrida integral (2026-11-27, versión final)

Sobre la versión con costo a 8 decimales, ajuste atómico, origen en el log, OCR de PDF escaneado y rechazo de versión sin cambios. 354 pruebas unitarias OK (Windows).

| Casos | Resultado |
|---|---|
| P02, P12, P13 | OK: OC 0000001512 muestra costo 0,2912 (guardado 0,29123); consulta con Valor total; pestaña Referencias de la 0000001511 con 0,3500 / 700,0000 y totales Referencias, Adicionales y Total OC |
| P07 | OK: editar la 0000001510 sin costos: "Todas las referencias deben tener un costo unitario mayor a cero" |
| P08 | Cubierto por la misma regla de P07 y sus pruebas unitarias (la confirmación exige antes fecha real, puerto, importación y cantidades recibidas) |
| P14 | OK: reporte de la 0000001513 con Valor referencias 4.740, Costos adicionales 0, Valor total OC 4.740 y el grupo Costo de la orden |
| P16, P17 | OK: Parámetros carga Zona Franca; /proforma-files 200, /externalimages/Proformas 404, ruta con .. 404 |
| P21–P24 | OK: carga de formato1.jpg (OC temporal 11) con aviso OCR; revisión, Como se leyó, edición de L1 (pasa a Identificada), Verificar con 3 pendientes de encabezado y Descartar con motivo |
| P25, P31, P33 | OK: diccionario, versiones 1–3 de la proforma 26G0910 y columna Origen (Manual / Proforma) |
| P28–P35 | OK el mismo día (ver casos) |

Observación: en el diálogo Descartar, el primer clic en el botón solo saca el foco del motivo; hay que pulsarlo de nuevo (informativo).
Capturas del manual de usuario tomadas en esta corrida.

### Pendientes de re-prueba tras compilar (correcciones de la corrida integral)

| # | Caso | Resultado esperado | Estado |
|---|---|---|---|
| P36 | Descartar una OC temporal escribiendo el motivo | Un solo clic en Descartar | OK 28/11: OC temporal 10 descartada con un clic tras escribir el motivo (también 13 y 14) |
| P37 | Revisión con transportadora y método guardados > recargar > Guardar encabezado | Sin error; transportadora y método se conservan (antes: excepción en AgentForwarderPicker y método en blanco) | OK 28/11: OC temporal 3 con Cargex/Magnun (agente 2) y Aéreo (método 7); se conservan al recargar y el segundo Guardar encabezado no falla |
| P38 | Cargar ajuste después de una versión descartada | Toma el número siguiente al mayor (la descartada conserva el suyo) | OK 28/11: con la OC 0000001513 Pendiente, carga de la v2 = versión 5 (OC temporal 13), descartada; nueva carga = versión 6 (OC temporal 14), descartada al cerrar la prueba |

## Defectos y observaciones

| Id | Tipo | Descripción | Estado |
|---|---|---|---|
| D01 | Defecto | El campo Costo unitario no permitía registrar el costo real con más de 4 decimales y, al mostrar solo 4, el error no se entendía. | Corregido (criterio de Andrés): el costo se guarda con 8 decimales (UNIT_COST decimal(18,8)); cálculos y validaciones usan el valor completo; en pantallas y reporte se muestra redondeado a 4. Re-probar. |
| O01 | Observación | En OC confirmadas el reporte mostraba la cantidad recibida junto al costo total calculado con la solicitada. | Resuelto (criterio de Andrés): en reporte y grillas, Cantidad solicitada, Costo unitario y Costo total se agrupan bajo "Costo de la orden (cantidad solicitada × costo unitario)"; la cantidad recibida va aparte; se muestran Valor referencias, Costos adicionales y Valor total OC. Re-probar P09, P13, P14. |
| O02 | Observación | En el diálogo de aprobación de ajustes el total al pie queda cortado por el ancho del diálogo (se ve al desplazar). | Informativo |

## Datos de prueba creados
- OC 0000001511 (PURCHASE_ORDER_ID 1523), proveedor NINGBO GECEN, VA-984 Azul, proforma PRUEBA-T1: creada, modificada, ajuste aprobado y confirmada.
- OC 0000001510: solo se intentó editar y confirmar (sin cambios guardados).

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

### FileWritingService con el DataAccess nuevo (main v7.0.0) — 29/11/2026

Comparte Aldebaran.DataAccess y DataAccess.Infraestructure con la Web, y esos proyectos cambiaron con las nuevas columnas y tablas de OC y proformas. Su propio código y SP_GET_INVENTORY_REPORT no cambian. Se probó con FileZilla Server local (127.0.0.1:21, usuario test) y las conexiones FTP reales desactivadas en la base de pruebas.

| Caso | Paso | Resultado |
|------|------|-----------|
| F01 | Arranque (Iniciar sin depurar) con CronExpression */5 | OK: los dos workers programados, sin filewritingservice-startup-error.txt. Sin CronExpression no arranca (KeyNotFoundException), porque el appsettings.json del repositorio no trae esas claves: en producción se conserva el appsettings.json actual |
| F02 | Excel 10:25 y 10:30 | OK: Inventarios_Xls.xlsx subido a 127.0.0.1 (14 s y 3 s); 10.878 filas |
| F03 | PDF 10:25 y 10:30 | OK: Inventarios_Pdf.pdf subido (98 s con el arranque de Chromium, 47 s después); 1.757 páginas |
| F04 | Contenido contra SP_GET_INVENTORY_REPORT (MU-357, VA-985, MU-496) | OK: igual al SP; incluye la OC 0000001515 creada desde proforma (4.000 al 15/01/2027), la 0000001513 ajustada (1.200) y el disponible de MU-357 Azul (690) después de la cancelación |
| F05 | Errores de EF por el modelo nuevo | OK: sin advertencias ni errores en log.logs |

Observación O-F01 (preexistente, no es de este cambio): en el PDF las fechas salen como MM/dd/yyyy y los miles con coma (01/15/2027, 4,000), según la cultura del equipo donde corre el servicio. Comparar con el PDF de producción; si allá salen en formato colombiano, es configuración regional del servidor.
