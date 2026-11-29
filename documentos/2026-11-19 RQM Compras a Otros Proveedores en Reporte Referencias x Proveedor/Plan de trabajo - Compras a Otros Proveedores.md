# Plan de trabajo – Compras a Otros Proveedores en Reporte Referencias x Proveedor (Opción B)

Fecha: 2026-11-28 · Rama: `RQM-OrdenesCompra_Proforma` · Opción aprobada: **B** (incluye A).
Criterios: `Criterios de desarrollo - Aldebaran.Web.md`. Scripts en `scripts\RQM Ordenes de Compra desde Proforma\Despliegue\` (14 en adelante) con `Reversa\` y pruebas en `Pruebas\`.

## Reglas
- Compra a otro proveedor: OC no cancelada (Pendiente, Ajuste en aprobación, Confirmada) de una referencia del proveedor consultado hecha a un proveedor distinto.
- Cantidad recibida solo para OC Confirmadas.
- Rango de fechas opcional sobre la fecha de solicitud de la OC.
- Opción "Incluir compras a otros proveedores" desactivada por defecto: sin ella el reporte queda exactamente igual.

## Decisión técnica
Se crea un SP nuevo `SP_GET_PROVIDER_REFERENCE_OTHER_PURCHASES` (@ProviderId, @PurchaseFrom, @PurchaseTo) en lugar de agregar parámetros y un segundo conjunto a `SP_GET_PROVIDER_REFERENCE_REPORT`:
- El SP del reporte no cambia: no hay riesgo de regresión ni de desincronizarlo con producción (T23 del RQM Homologados).
- Se consulta solo con la opción activa; el caso de uso cuelga las OC de cada referencia con un lookup (O(n)), sin repetir en SQL la lógica de filtros jerárquicos.

## Tareas
| T | Tarea | Prueba de aceptación | Estado |
|---|---|---|---|
| C1 | Script 14: SP nuevo + reversa + script de pruebas | Sin mismo proveedor ni canceladas; recibida solo en confirmadas; conteos y sumas = consulta directa; rango por fecha de solicitud | OK (dev: 13.295 filas, 3.816 pares proveedor-referencia; 2025: 4.669) |
| C2 | DataAccess (entidad, repositorio) y Application (filtro, árbol con OC por referencia y "También comprada a", filas de Excel por OC, validación de rango) | Pruebas unitarias: sin opción = igual que hoy; OC por (proveedor, referencia); proveedores sin repetir; filas de Excel por OC y referencia sin compras con columnas vacías; columnas actuales al inicio | OK (395 pruebas: 391 + 4 omitidas) |
| C3 | Filtro en pantalla: casilla "Incluir compras a otros proveedores" (No por defecto), rango de fechas opcional y validado, resumen de filtros | Sin opción = reporte actual; rango inválido rechazado; al desactivar se limpian las fechas; resumen "Compras a otros proveedores: Sí (rango)" | OK en pantalla 28/11 (bitácora C02–C06) |
| C4 | Pantalla, Imprimir y PDF: "También comprada a:" + tabla anidada de OC (proveedor, número, fecha, solicitada, recibida, estado) | Contenido = BD; saltos de página correctos | OK 28/11 (C03–C07, C09); Imprimir OK 29/11 (C10) |
| C5 | Excel con las filas por OC (con y sin inventario) | Filas = OC + referencias sin compras; columnas actuales conservadas | OK 28/11 (C08) |
| C6 | Prueba integral + regresión del reporte, bitácora, manuales funcional y técnico, video, LEEME (script 14) | — | En curso 28/11: pruebas, regresión, bitácora y LEEME OK; manuales y video en elaboración |
