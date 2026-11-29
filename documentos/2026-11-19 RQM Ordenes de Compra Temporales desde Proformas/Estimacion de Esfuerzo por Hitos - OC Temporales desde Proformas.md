# ESTIMACIÓN DE ESFUERZO POR HITOS – Órdenes de Compra Temporales desde Proformas

**Uso interno. No se entrega al cliente.** Insumo para calcular duración y costo de la propuesta.
**Fecha**: 2026-11-19 · **Base**: `PROPUESTA - Ordenes de Compra Temporales desde Proformas.docx`
**Estado**: ajustada con 6 proformas reales (2026-11-19). Ver `Analisis de proformas de muestra.md`.

## 1. Criterios
| Factor | Criterio |
|---|---|
| Perfil | Analista + Arquitecto + Desarrollador Senior .NET / Blazor / Radzen / SQL Server, conoce el codebase |
| Unidad | Horas efectivas · 8 h = 1 día hábil |
| Método | Tareas mínimas comprobables con regresión acumulada |
| Reutilización | Caso de uso de creación de OC (la conversión crea la OC por el flujo normal: tránsito, alarmas, tolerancias, Totvs), patrón de logs, carga y visualización de archivos del Catálogo de la Competencia, roles y menú |
| Lectura | Excel: lectura propia (ClosedXML) con mapeo de columnas. PDF, Word y JPG: servicio externo de lectura de documentos (modelo con salida estructurada); se encapsula detrás de una interfaz `IProformaReader` para poder cambiar de proveedor |
| Costo de operación | ~610 OC en los últimos 12 meses (≈ 50/mes). A USD 0,02–0,05 por proforma (1–2 páginas) ≈ **USD 1–3 al mes** |
| Riesgo | Reducido tras ver las muestras: las proformas traen el **código de artículo de PROMOS** y el color en inglés. Contingencia +10 % |

## 2. Hitos
### H1 – Base de datos — 8 h
| # | Tarea | Horas |
|---|---|---|
| 1.1 | Tablas OC temporal (encabezado, detalle con clasificación de línea y valor leído vs. elegido), archivo adjunto, estados y log | 5 |
| 1.2 | Roles, menú y configuración; scripts re-ejecutables con reversa | 2 |
| 1.3 | Script de pruebas | 1 |

### H2 – Dominio y Application — 12 h
| # | Tarea | Horas |
|---|---|---|
| 2.1 | Entidades, configuración EF, repositorios | 4 |
| 2.2 | Casos de uso: crear temporal, editar, aprobar (convierte usando el caso de uso de OC existente), descartar | 6 |
| 2.3 | Pruebas unitarias de reglas (no aprobar con líneas pendientes, bloqueo por proveedor) | 2 |

### H3 – Carga y almacenamiento del archivo — 4 h
| 3.1 | Carga PDF/Excel (.xlsx y .xls)/Word/JPG, validación de tipo y tamaño, carpeta configurada | 4 |
|---|---|---|

### H4 – Lectura de proformas — 22 h
| # | Tarea | Horas |
|---|---|---|
| 4.1 | Interfaz `IProformaReader` y modelo de proforma leída (encabezado + líneas) | 2 |
| 4.2 | Lector Excel: detección de tabla y mapeo de columnas (referencia, descripción, color, cantidad) | 8 |
| 4.3 | Integración con el servicio externo para PDF, Word y JPG: esquema de salida, conversión Word→PDF, manejo de errores, tiempos y reintentos | 10 |
| 4.4 | Normalización (cantidades, unidades, textos) | 2 |

### H5 – Validación contra Aldebaran — 17 h
| # | Tarea | Horas |
|---|---|---|
| 5.1 | Identificación del proveedor (NIT / nombre) | 2 |
| 5.2 | Cruce de referencias por código de artículo de PROMOS + color; respaldo por código del proveedor y nombre; candidatos por similitud | 6 |
| 5.3 | Diccionario de colores inglés → español administrable y tolerancia a errores de escritura ("sliver" → silver → Plata) | 3 |
| 5.4 | Líneas especiales: varios colores en una línea ("GREEN 2K GREY 2K"), misma referencia repetida (bonificación a precio 0), líneas que no son producto (cajas, empaques) → clasificación "Ignorar" | 2 |
| 5.5 | Clasificación Identificada / Por revisar / No encontrada / Bloqueada | 4 |

### H6 – Pantalla de revisión lado a lado — 16 h
| # | Tarea | Horas |
|---|---|---|
| 6.1 | Visor de la proforma (PDF/imagen; Excel y Word como vista convertida) | 5 |
| 6.2 | Grilla editable de la OC temporal con semáforo por línea y selección de candidatos | 8 |
| 6.3 | Acciones Aprobar / Descartar con confirmación y mensajes | 3 |

### H7 – Consulta, log y seguridad — 8 h
| # | Tarea | Horas |
|---|---|---|
| 7.1 | Consulta de OC temporales (pendientes, aprobadas, descartadas) con la proforma adjunta | 4 |
| 7.2 | Log de acciones (carga, modificación, aprobación, descarte) | 2 |
| 7.3 | Roles Cargar proformas y Aprobar órdenes de compra temporales | 2 |

### H8 – Configuración del servicio externo — 4 h
| 8.1 | Credenciales en configuración segura, límites de tamaño, registro de uso por documento (para control de costo) | 4 |
|---|---|---|

### H9 – Pruebas, documentación e instalación — 30 h
| # | Tarea | Horas |
|---|---|---|
| 9.1 | Calibración con proformas reales de PROMOS (ajuste de lectura y cruce) | 12 |
| 9.2 | Regresión del módulo de órdenes de compra (creación, confirmación, tolerancias, Totvs) | 4 |
| 9.3 | Estabilización / corrección de defectos | 6 |
| 9.4 | Manual funcional y técnico | 6 |
| 9.5 | Script y manual de despliegue (incluye configuración del servicio externo) | 2 |

## 3. Resumen
| Hito | Horas |
|---|---|
| H1 Base de datos | 8 |
| H2 Dominio y Application | 12 |
| H3 Carga de archivo | 4 |
| H4 Lectura de proformas | 22 |
| H5 Validación contra Aldebaran | 17 |
| H6 Pantalla de revisión | 16 |
| H7 Consulta, log y seguridad | 8 |
| H8 Servicio externo | 4 |
| H9 Pruebas, documentación, instalación | 30 |
| **Total** | **121 h ≈ 15,1 días** |
| Con contingencia +10 % | 133 h ≈ 16,6 días |

## 4. Traducción a la tabla de la propuesta (días hábiles, sin contingencia)
| Fase | Días |
|---|---|
| Preparación de equipo y ambientes | 0,5 |
| Exploración del negocio (análisis de proformas de muestra) | 1 |
| Desarrollo del sistema – (2) Iteraciones (H1–H8) | 11,5 |
| Documentación, pruebas integrales, estabilización y capacitación (H9.1–9.4) | 3,5 |
| Instalación | 0,5 |
| Acompañamiento en producción | 1 |
| **Total** | **18** |

Iteración 1: OC temporal, carga, lectura Excel, validación y aprobación (flujo completo con Excel). Iteración 2: PDF, Word y JPG.

## 5. Distribución de recursos (para la hoja de costos, mes 1)
| Rol | Horas | Dedicación |
|---|---|---|
| Senior Developer/Arquitecto (Javier) | 12 | 7% |
| Senior Developer (Andres) | 121 | 82% (18 de 22 días) |
| Analista de pruebas | 16 (+ prueba conjunta) | 9% |
| Analista funcional | 6 (+ revisión con cliente) | 3% |

Valor: calcular en la hoja de costos (4 roles, % de dedicación) y llevarlo a la tabla "Inversión y forma de pago". Agregar en la propuesta el **costo de operación mensual estimado** del servicio de lectura (≈ USD 1–3 al mes con el volumen actual).
