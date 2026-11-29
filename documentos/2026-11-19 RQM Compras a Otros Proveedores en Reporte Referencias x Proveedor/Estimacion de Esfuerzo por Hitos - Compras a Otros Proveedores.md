# ESTIMACIÓN DE ESFUERZO POR HITOS – Compras a Otros Proveedores en el Reporte de Referencias del Proveedor

**Uso interno. No se entrega al cliente.** Insumo para calcular duración y costo de la propuesta.
**Fecha**: 2026-11-19 · **Base**: `PROPUESTA - Compras a Otros Proveedores en Reporte Referencias x Proveedor.docx`

## 1. Criterios
| Factor | Criterio |
|---|---|
| Perfil | Analista + Arquitecto + Desarrollador Senior .NET / Blazor / Radzen / SQL Server, conoce el codebase |
| Unidad | Horas efectivas · 8 h = 1 día hábil |
| Método | Tareas mínimas comprobables con regresión acumulada |
| Reutilización | Reporte ya refactorizado en el RQM Homologados: `SP_GET_PROVIDER_REFERENCE_REPORT` con parámetros, caso de uso con árbol (`GetReportAsync`) y filas planas (`GetExportAsync`), filtros, Imprimir/PDF y Excel |
| Dato de volumen | BD de pruebas: 318 de 4.804 referencias con OC se compraron a más de un proveedor |
| Regla | Se consideran OC no canceladas; cantidad recibida solo de OC confirmadas |

---

## 2. Opción A – Otros proveedores de la referencia

### H1 – Base de datos — 4 h
| # | Tarea | Horas |
|---|---|---|
| 1.1 | Ajuste del SP: parámetros `@IncludeOtherProviders`, `@PurchaseFrom`, `@PurchaseTo`; otros proveedores por referencia (OC no canceladas, `STRING_AGG`); idempotente con reversa | 3 |
| 1.2 | Script de pruebas del SP (con/sin opción, con/sin rango, referencias con 1 y con varios proveedores) | 1 |

### H2 – Application — 3 h
| # | Tarea | Horas |
|---|---|---|
| 2.1 | Filtro y repositorio con los nuevos parámetros | 1 |
| 2.2 | Otros proveedores en el árbol y en las filas planas de exportación | 2 |

### H3 – Filtros en pantalla — 2 h
| 3.1 | Switch "Incluir compras a otros proveedores" (No por defecto), rango de fechas opcional, resumen de filtros | 2 |
|---|---|---|

### H4 – Visualización, Imprimir y PDF — 2 h
| 4.1 | Texto "También comprada a:" por referencia en pantalla, impresión y PDF | 2 |
|---|---|---|

### H5 – Excel — 1 h
| 5.1 | Columna "Otros proveedores" | 1 |
|---|---|---|

### H6 – Pruebas, documentación e instalación — 6 h
| # | Tarea | Horas |
|---|---|---|
| 6.1 | Prueba integral + regresión del reporte (filtros, con/sin inventario, Excel) | 2 |
| 6.2 | Estabilización / corrección de defectos | 1 |
| 6.3 | Actualización manual funcional y técnico | 2 |
| 6.4 | Script y manual de despliegue | 1 |

### Resumen Opción A
| Hito | Horas |
|---|---|
| H1 Base de datos | 4 |
| H2 Application | 3 |
| H3 Filtros | 2 |
| H4 Visualización / PDF | 2 |
| H5 Excel | 1 |
| H6 Pruebas, documentación, instalación | 6 |
| **Total** | **18 h ≈ 2,25 días** |

### Tabla de la propuesta – Opción A (días hábiles)
| Fase | Días |
|---|---|
| Preparación de equipo y ambientes | 0,5 |
| Exploración del negocio | 0 |
| Desarrollo del sistema – (1) Iteración (H1–H5) | 1,5 |
| Documentación, pruebas integrales, estabilización y capacitación (H6.1–6.3) | 0,5 |
| Instalación | 0,5 |
| Acompañamiento en producción | 0,5 |
| **Total** | **3,5** |

---

## 3. Opción B – Detalle de las compras a otros proveedores (incluye la Opción A)

### H1 – Base de datos — 6 h
| # | Tarea | Horas |
|---|---|---|
| 1.1 | Lo de la Opción A | 3 |
| 1.2 | Segundo conjunto de resultados con el detalle por OC: proveedor, número, fecha, solicitada, recibida (solo confirmadas), estado | 2 |
| 1.3 | Script de pruebas (incluye OC pendientes, en aprobación y confirmadas con diferencias) | 1 |

### H2 – Application — 5 h
| # | Tarea | Horas |
|---|---|---|
| 2.1 | Filtro y repositorio con los nuevos parámetros y el segundo conjunto | 2 |
| 2.2 | Detalle de OC anidado por referencia en el árbol (agrupación O(n)) y filas planas por OC | 3 |

### H3 – Filtros en pantalla — 2 h
| 3.1 | Igual a la Opción A | 2 |
|---|---|---|

### H4 – Visualización, Imprimir y PDF — 5 h
| # | Tarea | Horas |
|---|---|---|
| 4.1 | Proveedores adicionales + tabla anidada de OC por referencia | 3 |
| 4.2 | Impresión y PDF con la tabla anidada (saltos de página, anchos) | 2 |

### H5 – Excel — 3 h
| 5.1 | Una fila por OC a otro proveedor con las columnas del detalle, conservando las columnas actuales | 3 |
|---|---|---|

### H6 – Pruebas, documentación e instalación — 9 h
| # | Tarea | Horas |
|---|---|---|
| 6.1 | Prueba integral + regresión; conteos de OC contra BD | 3 |
| 6.2 | Estabilización / corrección de defectos | 2 |
| 6.3 | Actualización manual funcional y técnico | 3 |
| 6.4 | Script y manual de despliegue | 1 |

### Resumen Opción B
| Hito | Horas |
|---|---|
| H1 Base de datos | 6 |
| H2 Application | 5 |
| H3 Filtros | 2 |
| H4 Visualización / PDF | 5 |
| H5 Excel | 3 |
| H6 Pruebas, documentación, instalación | 9 |
| **Total** | **30 h ≈ 3,75 días** |

### Tabla de la propuesta – Opción B (días hábiles)
| Fase | Días |
|---|---|
| Preparación de equipo y ambientes | 0,5 |
| Exploración del negocio | 0 |
| Desarrollo del sistema – (1) Iteración (H1–H5) | 3 |
| Documentación, pruebas integrales, estabilización y capacitación (H6.1–6.3) | 1 |
| Instalación | 0,5 |
| Acompañamiento en producción | 0,5 |
| **Total** | **5,5** |

Diferencia B − A: **+12 h / +2 días**.

---

## 4. Distribución de recursos (para la hoja de costos, mes 1)
| Rol | Opción A | Opción B |
|---|---|---|
| Senior Developer/Arquitecto (Javier) | 2 h · 1% | 3 h · 2% |
| Senior Developer (Andres) | 18 h · 16% (3,5 de 22 días) | 30 h · 25% (5,5 de 22 días) |
| Analista de pruebas | 2 h (+ prueba conjunta) · 1% | 4 h (+ prueba conjunta) · 2% |
| Analista funcional | 1 h (+ revisión con cliente) · 1% | 2 h (+ revisión con cliente) · 1% |

Valor: calcular en la hoja de costos (4 roles, % de dedicación) y llevarlo a la tabla "Inversión y forma de pago".
