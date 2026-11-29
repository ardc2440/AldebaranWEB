# ESTIMACIÓN DE ESFUERZO POR HITOS – Alerta de OC en Tránsito por Pedidos Anulados

**Uso interno. No se entrega al cliente.** Insumo para calcular duración y costo de la propuesta.
**Fecha**: 2026-11-19 · **Base**: `PROPUESTA - Alerta de OC en Transito por Pedidos Anulados.docx`

## 1. Criterios
| Factor | Criterio |
|---|---|
| Perfil | Analista + Arquitecto + Desarrollador Senior .NET / Blazor / Radzen / SQL Server, conoce el codebase |
| Unidad | Horas efectivas · 8 h = 1 día hábil |
| Método | Tareas mínimas comprobables con regresión acumulada |
| Reutilización | Patrón de alarmas del Tablero (`DashboardNotificationComponents`), Alarmas por funcionario, log de visualización, cola de correos (NotificationProcessor), notificación de escritorio existente (`wwwroot/js/notifications.js` + preferencia `EnableNotifications` en `MainLayout`), triggers de EF de pedidos (`Aldebaran.DataAccess/Core/Triggers/Orders`) |
| Supuesto | La OC en tránsito = estados Pendiente y Solicitando aprobación. La relación pedido–OC es por referencia común |
| Notificación de escritorio | Confirmado por Andrés (2026-11-19): ya existe el envío por criterio a todos los usuarios conectados con el permiso de esa notificación; solo se agrega el nuevo criterio |

## 2. Hitos
### H1 – Base de datos — 7 h
| # | Tarea | Horas |
|---|---|---|
| 1.1 | Estructura de la alerta (encabezado pedido/tipo de anulación y detalle referencia–OC–cantidades), índices | 3 |
| 1.2 | Tipo de alarma, rol de consulta, opción de menú y configuración de correo; scripts re-ejecutables con reversa | 3 |
| 1.3 | Script de pruebas | 1 |

### H2 – Detección (Application / triggers) — 8 h
| # | Tarea | Horas |
|---|---|---|
| 2.1 | Puntos de disparo: cancelación, cierre con pendiente y modificación que disminuye cantidades (incluye flujo de solicitudes aprobadas) | 3 |
| 2.2 | Caso de uso: cantidad liberada, OC en tránsito por referencia, disponible resultante; registro de la alerta en la misma transacción | 4 |
| 2.3 | Pruebas unitarias del cálculo | 1 |

### H3 – Alarma en el Tablero — 8 h
| # | Tarea | Horas |
|---|---|---|
| 3.1 | Componente de la alarma en el Tablero (lista, contador) siguiendo el patrón actual | 4 |
| 3.2 | Diálogo de detalle (pedido, referencias, OC en tránsito, disponible resultante) y marcar como vista | 3 |
| 3.3 | Registro de visualización | 1 |

### H4 – Asignación y consulta de log — 4 h
| # | Tarea | Horas |
|---|---|---|
| 4.1 | Nuevo tipo en Alarmas por funcionario | 2 |
| 4.2 | Consulta en Log de inventarios (visualización de la alarma) | 2 |

### H5 – Correo — 4 h
| 5.1 | Plantilla HTML y encolado al NotificationProcessor para los funcionarios asignados | 4 |
|---|---|---|

### H6 – Notificación de escritorio — 2 h
| # | Tarea | Horas |
|---|---|---|
| 6.1 | Nuevo criterio de notificación ligado al permiso de la alarma, usando el mecanismo existente | 1 |
| 6.2 | Clic en la notificación abre el detalle de la alarma | 1 |

### H7 – Pruebas, documentación e instalación — 12 h
| # | Tarea | Horas |
|---|---|---|
| 7.1 | Prueba integral + regresión de pedidos (cancelación, cierre, modificación, solicitudes) y del Tablero | 4 |
| 7.2 | Estabilización / corrección de defectos | 3 |
| 7.3 | Manual funcional y técnico | 4 |
| 7.4 | Script y manual de despliegue | 1 |

## 3. Resumen
| Hito | Horas |
|---|---|
| H1 Base de datos | 7 |
| H2 Detección | 8 |
| H3 Alarma en Tablero | 8 |
| H4 Asignación y log | 4 |
| H5 Correo | 4 |
| H6 Notificación de escritorio | 2 |
| H7 Pruebas, documentación, instalación | 12 |
| **Total** | **45 h ≈ 5,6 días** |

## 4. Traducción a la tabla de la propuesta (días hábiles)
| Fase | Días |
|---|---|
| Preparación de equipo y ambientes | 0,5 |
| Exploración del negocio | 0 |
| Desarrollo del sistema – (1) Iteración (H1–H6) | 4 |
| Documentación, pruebas integrales, estabilización y capacitación (H7.1–7.3) | 1,5 |
| Instalación | 0,5 |
| Acompañamiento en producción | 0,5 |
| **Total** | **7** |

## 5. Distribución de recursos (para la hoja de costos, mes 1)
| Rol | Horas | Dedicación |
|---|---|---|
| Senior Developer/Arquitecto (Javier) | 4 | 3% |
| Senior Developer (Andres) | 45 | 32% (7 de 22 días) |
| Analista de pruebas | 5 (+ prueba conjunta) | 3% |
| Analista funcional | 2 (+ revisión con cliente) | 1% |

Valor: calcular en la hoja de costos (4 roles, % de dedicación) y llevarlo a la tabla "Inversión y forma de pago".
