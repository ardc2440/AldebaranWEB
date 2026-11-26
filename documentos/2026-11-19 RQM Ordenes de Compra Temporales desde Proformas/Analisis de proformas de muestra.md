# Análisis de proformas de muestra – OC Temporales desde Proformas

**Uso interno.** Fecha: 2026-11-19 · 6 proformas de 5 proveedores, entregadas por PROMOS.

## 1. Muestras
| Archivo | Proveedor | Formato | Cómo se lee | Líneas |
|---|---|---|---|---|
| BND.pdf | BND (Hong Kong) | PDF con texto (Reporting Services), 2 páginas | Texto extraíble | 1 |
| formato1.jpg | Ningbo Gecen Promotion & Gift | JPG escaneado | Requiere lectura de imagen | 5 (2 colores en una celda combinada) |
| PROFORMA 2026CMP0914LE.docx | Ningbo Universal Dragon | Word con tabla e imágenes | Tabla de Word | 3 |
| PROFORMA 2026CMP1116LE.docx | Ningbo Universal Dragon | Word con tabla | Tabla de Word | 1 |
| PROFORMA 26G0910-1.xlsx | Hangzhou Prostar | Excel moderno | Celdas | 1 |
| PROFORMA PROL2610.xls | Zhongshan Foodstuffs (llaveros) | Excel 97-2003 | Celdas | 15 + 2 de empaque |

## 2. Hallazgos que favorecen la solución
- **Todas traen el código de artículo de PROMOS** (VA-984, MU-357, ML-399, MU-211-1, VA-1302, MU-496), en columnas con nombres distintos: "Ref", "Customer Item", "Customer No.", "REF.", o al inicio de la descripción.
- En la BD el artículo y sus referencias se encuentran con ese código y el **color** (referencia = color). Ej.: VA-984 → 01 Azul, 02 Gris, 03 Rojo, 04 Verde.
- Todas traen el código del proveedor (BC13, PC028B, LY675…), útil como respaldo.
- Encabezado consistente: número de proforma, fecha, proveedor, fecha de entrega/despacho.

## 3. Casos especiales que hay que manejar
1. **Colores en inglés** (Blue, Green, Silver, Black) vs. referencias en español → diccionario administrable.
2. **Errores de escritura** del proveedor: "sliver" por silver.
3. **Varios colores en una línea**: "GREEN 2k GREY 2K" (4.000 pcs) → dos líneas de 2.000.
4. **Celdas combinadas** en el JPG (un ítem con dos colores y cantidades).
5. **Misma referencia repetida** con precio 0 (bonificación de 1.500 pcs en ML-367) → se suma o se deja como línea aparte según decida PROMOS.
6. **Líneas que no son producto**: cajas de regalo, empaques → clasificación "Ignorar".
7. **Artículos personalizados que no existen** en Aldebaran (VA-984-SURA) → "No encontrada".
8. **Colores no registrados** (VA-1302 "Light Gray" vs. referencia "Gris") → "Por revisar".
9. Fecha en Excel como número de serie (46337) → conversión.
10. Formatos .xls antiguos además de .xlsx.

## 4. Conclusión para la estimación
- Factible para los 4 formatos. El cruce es más sencillo de lo previsto gracias al código de artículo de PROMOS.
- Se agregan 5 h a H5 (diccionario de colores y líneas especiales) y se baja la contingencia a 10 %.
- Volumen: ~610 OC en 12 meses (≈ 50/mes) → costo de operación del servicio de lectura ≈ USD 1–3 mensuales.

## 5. Preguntas para PROMOS
1. Las bonificaciones (misma referencia a precio 0), ¿se suman a la línea principal o van como línea aparte en la OC?
2. Las líneas de empaque (cajas de regalo), ¿se ignoran siempre?
3. ¿Quién mantiene el diccionario de colores inglés → español?
