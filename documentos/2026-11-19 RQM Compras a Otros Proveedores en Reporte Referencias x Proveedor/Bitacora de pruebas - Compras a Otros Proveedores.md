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
