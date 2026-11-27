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

## Defectos y observaciones

| Id | Tipo | Descripción | Estado |
|---|---|---|---|
| D01 | Defecto | El campo Costo unitario no permitía registrar el costo real con más de 4 decimales y, al mostrar solo 4, el error no se entendía. | Corregido (criterio de Andrés): el costo se guarda con 8 decimales (UNIT_COST decimal(18,8)); cálculos y validaciones usan el valor completo; en pantallas y reporte se muestra redondeado a 4. Re-probar. |
| O01 | Observación | En OC confirmadas el reporte mostraba la cantidad recibida junto al costo total calculado con la solicitada. | Resuelto (criterio de Andrés): en reporte y grillas, Cantidad solicitada, Costo unitario y Costo total se agrupan bajo "Costo de la orden (cantidad solicitada × costo unitario)"; la cantidad recibida va aparte; se muestran Valor referencias, Costos adicionales y Valor total OC. Re-probar P09, P13, P14. |
| O02 | Observación | En el diálogo de aprobación de ajustes el total al pie queda cortado por el ancho del diálogo (se ve al desplazar). | Informativo |

## Datos de prueba creados
- OC 0000001511 (PURCHASE_ORDER_ID 1523), proveedor NINGBO GECEN, VA-984 Azul, proforma PRUEBA-T1: creada, modificada, ajuste aprobado y confirmada.
- OC 0000001510: solo se intentó editar y confirmar (sin cambios guardados).
