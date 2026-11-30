# Bitácora – Correcciones de producción y OC manual desde proforma (2026-11-30)

Rama: `fix-proformas-oc-manuales` (desde `main` v7.0.0). Pruebas unitarias: 405 OK + 4 omitidas = 409.
Ambiente: desarrollo (localhost:6001, base Aldebaran), usuario Admin, Chrome.

## Errores reportados en producción
| # | Error | Causa | Corrección | Commit |
|---|---|---|---|---|
| E1 | Proforma 26TW-413 (Ningbo Topway): eligen Marítimo pero Verificar sigue pidiendo método de envío y no deja seguir | Verificar/Aprobar leían lo guardado; el encabezado no estaba guardado y la recarga borraba la selección | Verificar, Aprobar y Aplicar ajuste guardan antes el encabezado; guardar/agregar línea conserva lo digitado en el encabezado | 79c112a |
| E2 | Lápiz de editar línea no se ve | La grilla de líneas es más ancha que su espacio y la columna quedaba fuera de la vista | Columna del lápiz congelada a la derecha con texto "Editar línea" | 79c112a |
| E3 | (Hallado en la prueba) HO-361 sin código en la 26TW-413 | El código va en una fila y las cifras 6 filas más abajo | El intérprete asigna el código leído hasta 8 filas antes | 3533ec8 |
| E4 | (Hallado en la prueba) El diálogo proponía guardar "for" como color Gris | Proponía la primera palabra de descripciones largas | Solo propone con textos de hasta 3 palabras | 3533ec8 |
| E5 | (Hallado en la prueba) Agente sin métodos de envío deja la lista vacía sin explicación (prod: Maxfreight y Eternity Int'l Freight) | Datos | Aviso en la revisión | 79c112a |

## Cambio: proforma sobre OC manual en tránsito
Reglas (aprobadas por Andrés): ver `ProformaAdjustmentRules.DecideExistingPurchaseOrder` y el comparador.
- Una OC Pendiente del proveedor con el mismo número de proforma → la proforma se carga como ajuste de esa OC.
- OC Confirmada o en "Ajuste en aprobación" → se rechaza. Varias OC no canceladas → se rechaza. OC cancelada → carga nueva.
- Referencias de la OC manual que no vienen en la proforma → se conservan; el usuario decide "Eliminar de la OC" / "Mantener en la OC".
Commits: 040c3ef, 20d93a7, 83befd4, e2864b9, 69526d8.

## Casos probados en pantalla
| # | Caso | Resultado |
|---|---|---|
| P1 | 26TW-413: transportadora/agente/método sin guardar → Verificar | OK: conserva la selección; solo pide fecha y la línea |
| P2 | Lápiz visible en la línea; asignar HO-361 Gris | OK |
| P3 | Fecha digitada sin guardar + guardar línea | OK: la fecha se conserva (OC temporal 3) |
| P4 | Aprobar 26TW-413 | OK: OC 0000001516, Aurora/Marítimo, 15/01/2027, 3.000 × 0,75 |
| P5 | Volver a cargar 26TW-413 | OK: lee HO-361 → Gris identificada; rechaza "no cambia la OC 0000001516" (ajuste de OC creada desde proforma, regresión) |
| P6 | Cargar 2026CMP0914LE con la OC temporal 3 pendiente | OK: rechaza "ya está cargada y pendiente" |
| P7 | Descartar OC temporal 3 y cargar 2026CMP0914LE | OK: OC temporal 18, versión 2, ajuste de la OC manual 0000001418 |
| P8 | Variaciones de la OC manual | OK: 4 cambios de costo; 5 referencias "No viene en la proforma: se conserva" |
| P9 | Eliminar de la OC / Mantener en la OC (VA-505) | OK en ambos sentidos; lápiz de la línea retirada deshabilitado con explicación |
| P10 | Aplicar ajuste | OK: OC 0000001418 con 8 líneas, precios cargados en las 4 de la proforma, 4 conservadas sin cambios, VA-505 retirada, total 7.840 |
| P11 | OC manual Confirmada (PROL2610 / 0000001478) | OK: rechaza "está en estado Confirmada" (mensaje ajustado en 69526d8) |
| P12 | OC manual en "Ajuste en aprobación" | OK: rechaza |
| P13 | Dos OC con el mismo número de proforma | OK: rechaza listando 0000001289 y 0000001478 |
| P14 | Solo OC cancelada | OK: carga nueva (OC temporal 19, descartada luego) |
| P15 | Pantallas Proformas cargadas, Diccionario, Parámetros, Gestionar OC | OK: botones de acción visibles |

## Hallazgos de ambiente (no del código)
- Desarrollo: `SP_CUSTOMER_ORDERS_AFFECTED_BY_PURCHASE_ORDER_UPDATE` dio tiempo de espera desde el site después de un error previo; con reinicio del site respondió normal.
- Error 547 con `CK_TEMPORARY_PURCHASE_ORDER_VARIATIONS_TYPE` al guardar variaciones informativas: corregido en 83befd4 (solo se guardan las que cambian la OC).

## Vista previa de Word y Excel (commits 3cd5f09, b8952ec)
- Pestaña Documento: enlace "Ver el original" siempre visible; Word (.docx) y Excel (.xls/.xlsx) se muestran en la página como HTML (texto, tablas con celdas combinadas, hojas, imágenes). PDF e imágenes sin cambio.
- Seguridad: texto codificado, sin SVG ni código del archivo. Límite 400 filas x 40 columnas por hoja/tabla, con aviso.
- La vista previa se arma después de mostrar la página (indicador "Preparando la vista previa..."), fuera del hilo del circuito y sin base de datos.

| # | Prueba | Resultado |
|---|--------|-----------|
| P16 | Word 2026CMP0914LE (OC temporal 18): encabezado, tabla y 5 fotos | OK |
| P17 | Word 2026CMP1116LE (4): tabla y 2 imágenes, 3,8 s | OK |
| P18 | Excel 97 PROL2610.xls (19): logo, tabla, 23 imágenes, ML-121 visible | OK |
| P19 | Excel 26G0910-1.xlsx (12): tabla y 3 imágenes; indicador de carga visible y vista previa 0,25 s después de la página | OK |
| P20 | PDF (17): sigue en el visor del navegador | OK |
| P21 | Pruebas unitarias: 421 (12 nuevas de ProformaDocumentPreviewerTests) | OK |

Nota: la primera apertura de un Excel tras subir el site puede tardar más (arranque en frío de NPOI); ya no bloquea la página.
