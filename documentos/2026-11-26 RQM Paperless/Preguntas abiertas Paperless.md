# Preguntas abiertas – RQM Paperless (uso interno)

Nota: las preguntas abiertas se incluyeron en la propuesta (sección PREGUNTAS PARA CONFIRMACIÓN DEL PROCESO).

Fecha: 2026-11-26. Definiciones asumidas en la propuesta que se deben validar con PROMOS.

## Cartera
1. ¿Qué información sale hoy de la verificación (cupo, saldo vencido, días de mora, garantías)? La propuesta asume solo resultado + observación + adjunto.
2. ¿Se debe guardar algún dato numérico (saldo, cupo) o basta la observación?
3. Si se rechaza: la propuesta asume "Retenido por cartera", aviso a la asesora, reenvío o cancelación. ¿Correcto? ¿Hay vencimiento del retenido?
4. ¿Todos los pedidos pasan por cartera o hay clientes exentos (contado, anticipos)?

## Arte
5. ¿Quién diseña (interno/externo) y quién debe aprobar: el cliente directamente o la asesora con soporte?
6. ¿Cuántas versiones suelen hacerse? ¿Se necesita plazo/alarma de arte sin aprobar?

## Satélites y bodega
7. Recepción por componente: ¿la regla "listas = mínimo de componentes recibidos" es correcta?
8. ¿Puede cambiarse la asignación de satélites después de un primer traslado?
9. RESUELTA (2026-11-26): en proceso → sin marcación, siguen a remisión y cierre; Pendientes → nuevo flujo como sin marcación, PROMOS ajusta la marca uno a uno. La marca no se modifica tras aprobación de cartera.

## Entrega
10. ¿Los transportistas son propios, de transportadoras o ambos? ¿Usuario por transportadora o por conductor?
11. ¿El código OTP va siempre al correo del cliente del pedido aunque el destinatario sea otro? (Así está planteado.)
12. Publicación de la página externa: ¿PROMOS dispone de dominio/servidor público y certificado SSL?
13. ¿Totvs usa el estado o el despacho del pedido? Revisar impacto del nuevo significado de Despacho en ArchivosTotvs.

## Decisión técnica pendiente (interna, no va en la propuesta)
14. Cierre de remisión automático al firmar: definir en diseño si (a) se reutiliza el Despacho actual como la remisión, con estados (Generada / Entregada-Cerrada), o (b) se crea la remisión como entidad nueva y el Despacho se genera replicando su información al firmar. No cambia la funcionalidad comprometida.
