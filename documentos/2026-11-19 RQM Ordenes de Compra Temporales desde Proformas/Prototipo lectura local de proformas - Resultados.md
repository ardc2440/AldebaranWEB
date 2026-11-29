# Prototipo de lectura local de proformas – Resultados

**Uso interno.** Fecha: 2026-11-25. Objetivo: validar la lectura 100 % local (sin servicios externos ni costo de operación).

## Herramientas (todas gratuitas, en el servidor)
| Formato | Lectura | Observación |
|---|---|---|
| .xls / .xlsx | NPOI | Celdas exactas; fechas en número de serie convertidas |
| .docx | OpenXML SDK | Tablas exactas |
| PDF con texto | PdfPig | Palabras con posición → filas y celdas |
| JPG / PDF escaneado | Tesseract OCR + preprocesamiento de imagen (gris, escala, nitidez, umbral) | En producción: paquete NuGet Tesseract + SixLabors.ImageSharp (ya usado en la solución) |

Intérprete único de reglas: código PROMOS por patrón, cantidad × precio = valor para ubicar las cifras sin depender
de columnas, diccionario de colores con tolerancia a errores de escritura, separación de líneas multicolor
("GREEN 2k GREY 2K"), líneas sin código = Ignorar, consolidación de referencias repetidas con costo promediado,
proveedor por coincidencia de nombre (palabras poco frecuentes pesan más) y estado Bloqueada si la referencia no está
asociada al proveedor de la proforma.

## Resultados por proforma
| Proforma | Proveedor | N.º / fecha | Líneas producto leídas | Estado |
|---|---|---|---|---|
| BND.pdf | OK | OK / OK | 1 de 1 | Por revisar (LIGHT GRAY vs Gris) |
| formato1.jpg (escaneado) | OK | – / OK | 2 de 5 | VA-984 (2 colores en celda combinada) y VA-984-SURA no leídas: se completan a mano |
| 2026CMP0914LE.docx | OK | OK / OK | 4 de 4 (3 filas, una separada en 2 colores) | Identificadas; total 7.840,00 = proforma |
| 2026CMP1116LE.docx | OK | OK / OK | 1 de 1 | Identificada; 2.230,00 = proforma |
| 26G0910-1.xlsx | OK | OK / OK | 1 de 1 | Identificada; 3.980,00 = proforma |
| PROL2610.xls | OK | OK / OK (serie Excel) | 14 de 14 + 2 empaques ignorados | 13 identificadas, ML-356 por revisar (black+silver, solo existe Silver); ML-367 consolidada con la bonificación |

**Total:** 23 de 26 líneas de producto leídas (88 %), 21 identificadas automáticamente; proveedor 6/6, número 5/6, fecha 6/6.
Formatos digitales (PDF con texto, Word, Excel): 21 de 21. Escaneado: 2 de 5.

## Hallazgos para decidir
1. **Redondeo al consolidar**: ML-367 (3.500 a 0,3395 + 1.500 a 0) da 0,23765 por unidad; con 4 decimales queda 0,2377 y el
   total sube 0,25 USD frente a la proforma (18.140,70 vs 18.140,45). Con 4 decimales no siempre se conserva el total exacto.
2. **Sin color o con acabado** (ML-TOYOTA sin color, ML-345 "matt"): si el artículo tiene una sola referencia se asigna con nota.
3. **Escaneados**: lectura parcial esperada; tiempo de OCR ≈ 25 s por imagen de alta resolución.
4. Una referencia puede estar asociada a varios proveedores (provider_references); la validación Bloqueada usa esa relación.
