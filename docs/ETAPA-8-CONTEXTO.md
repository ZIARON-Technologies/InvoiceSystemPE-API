# Etapa 8 — Cierre funcional tributario e integraciones

## Objetivo

Cerrar las funcionalidades propias de InvoiceSystemPE antes de la etapa técnica de infraestructura. Esta etapa no
configura Azure, proveedores reales de correo/SMS, pagos, OCR, despliegues ni pruebas beta manuales.

## Alcance aprobado

1. Guía de Remisión Electrónica (GRE) remitente y transportista: registro, ítems, traslado, series, numeración,
   validación, XML, firma, envío, CDR, reintentos, PDF, QR, descarga, impresión, API interna y API pública.
2. Integración profesional: webhooks firmados, historial y reintentos; descarga masiva de XML/PDF/CDR y exportación
   SIRE de ventas.
3. Gestión de empresas: salida voluntaria de una empresa y desactivación lógica de una empresa sin perder historial.
4. Operaciones tributarias pendientes: anticipos, detracciones, retenciones, percepciones y exportación cuando
   corresponda al comprobante.

## Fuera de alcance

- Carga masiva desde Excel o fotografía/OCR.
- Comprobantes recurrentes.
- Portal de soporte, tickets e incidencias.
- IA, Restaurant OS, CRM, cupones, referidos, pagos y pasarela.
- Proveedores reales, Azure, Key Vault real, Blob, correo/SMS real, staging, producción y pruebas beta manuales.
- Manuales PDF o Word; se actualizan solamente Swagger y documentos Markdown técnicos.

## Fuentes y reglas GRE

- SUNAT distingue GRE remitente, GRE transportista y GRE por evento. Esta etapa cubre las dos primeras; GRE por
  evento queda para una ampliación posterior si se necesita el caso de transbordo o reinicio de traslado.
- La GRE remitente corresponde al tipo `09` y usa series del SEE del contribuyente que empiezan con `T`; la GRE
  transportista corresponde al tipo `31` y usa series que empiezan con `V`.
- El motivo de traslado de la GRE remitente se valida contra el catálogo 20 del Anexo 8.
- La GRE se limita al transporte terrestre. Las validaciones finales se confirmarán en la prueba beta global.
- El envío GRE usa la API REST oficial: XML firmado dentro de un ZIP, ZIP y SHA-256 en Base64, ticket de recepción y consulta posterior del CDR. No se reenvía una GRE que ya tenga ticket.
- La API pública versionada expone GRE en `api/v1/guias-remision` y exige `X-Api-Key`; solo opera sobre la empresa vinculada a la clave.

Fuentes: SUNAT, "Guía de Remisión Electrónica - GRE", "Manual de Servicios GRE", "Manual URL – GRE" (`docs/sunat/fuentes/Manual_URL_GRE.xlsx`), "Preguntas frecuentes" y "Motivos de traslado", consultadas el 19 nov 2026; ver también `docs/PENDIENTES.md`.

## Criterios de cierre de código

- Aislamiento multiempresa, permisos, idempotencia y auditoría en cada módulo nuevo.
- Secretos, URLs de proveedores y credenciales solo en configuración o User Secrets.
- Endpoints documentados en Swagger; README, pendientes y guía de integración actualizados.
- Pruebas automatizadas disponibles en verde y migración base sin cambios pendientes.

## Avance de backend

Implementado: GRE remitente y transportista con series, numeración, aislamiento multiempresa, XML firmado, envío REST oficial (ZIP/Base64/SHA-256), OAuth SOL, ticket, consulta de CDR, Worker y reintentos; XML/CDR/PDF A4/ticket/QR, API interna y pública v1. También quedaron incluidos webhooks, descarga masiva, SIRE, salida y desactivación lógica de empresas en los cambios de esta etapa.

Verificado el 19 nov 2026: compilación Release sin advertencias, 251 pruebas unitarias y 60 de integración correctas, y EF Core sin cambios de modelo pendientes. La prueba real GRE queda diferida: SUNAT no ofrece beta remota para GRE y el ZIP XSD disponible no contiene `UBL-DespatchAdvice`; se valida con SFS/SUNAT y credenciales reales antes de producción.

## Avance de frontend y revisión (19 nov 2026)

Frontend implementado en `InvoiceSystemPE-UI`: emitir guía y guías emitidas (con detalle, envío y descargas),
webhooks con historial de avisos y secreto de un solo uso, descarga ZIP de XML/CDR/PDF y exportación SIRE en
"Ventas por período", y salir o desactivar la empresa en "Datos de la empresa". Ver
`docs/ETAPA-8-GRE-INTEGRACION.md` (sección "Interfaz web").

Correcciones de backend hechas en la revisión: series T/V, aislamiento de empresa al enviar o imprimir una GRE,
idempotencia real, validaciones por tipo y modalidad, reintento infinito de webhooks fallidos y endpoints de eventos e
historial de webhooks. Queda abierto, con prioridad alta, completar el XML de la GRE (`docs/PENDIENTES.md`, L1 y L2).
Verificado: compilación sin advertencias, 260 pruebas unitarias y 60 de integración, EF Core sin cambios de modelo;
UI con 80 pruebas y `ng build` dentro del presupuesto.

## Cierre funcional (20 nov 2026)

A pedido de Wilmer, la Etapa 8 cierra todo lo funcional para que la Etapa 9 sea solo pruebas integrales, validación con
SUNAT y proveedores (correo, SMS, Azure, Key Vault, despliegue).

**GRE completa (L1 y L2).** El contrato pasó a grupos (`destinatario`, `proveedor`, `comprador`, `remitente`, `pagador`,
`partida`, `llegada`, `transportista`, `conductor`, `documentos`) con las reglas por motivo y modalidad: proveedor en
02/07, comprador en 03, establecimientos en 04, descripción en 13, destinatario = la empresa en 02/04/07/18, vehículo
M1/L, registro MTC, quién paga el flete y remitente en la GRE 31, conductor con nombres y apellidos separados y hasta 10
documentos relacionados (catálogo 61). `GuiaRemisionXmlBuilder` se reescribió según el XSD y la hoja de validaciones;
cinco escenarios se validan contra `UBL-DespatchAdvice-2.1.xsd`. El enlace de consulta del CDR va al QR del PDF.
Motivos 08, 09 y 19 (DAM) quedan fuera de alcance. Detalle en `docs/ETAPA-8-GRE-INTEGRACION.md`.

**Operaciones de la factura (L10).** `DatosEmision` recibe `tipoOperacion`, `tipoCambio`, `detraccion`, `percepcion`,
`retencionIgv`, `esAnticipo` y `anticipos`:

| Operación | Regla principal | XML |
|---|---|---|
| Exportación (0200/0201) | Ítems con afectación 40, cliente sin RUC ni DNI, sin IGV | Sin país PE en el cliente |
| Detracción (1001) | Bien o servicio del catálogo 54, porcentaje, cuenta del Banco de la Nación (por defecto `Empresa.CuentaDetracciones`), medio de pago del catálogo 59; monto en soles sin decimales | Leyenda 2006, `PaymentMeans` y `PaymentTerms` Detraccion |
| Percepción (2001) | Régimen 51 (2 %), 52 (1 %) o 53 (0,5 %), solo al contado, importes en soles | Leyenda 2000, cargo 51/52/53 y `PaymentTerms` Percepcion |
| Retención del IGV | Cliente agente de retención, total de más de S/ 700, solo en venta interna | Descuento 62 (3 %) |
| Anticipos | Facturas `esAnticipo` aceptadas del mismo cliente y moneda, una sola vez (`GET api/comprobantes/anticipos`) | Referencia 02, `PrepaidPayment`, descuentos 04/05/06, `PrepaidAmount` e IGV sobre la base reducida |

Con tipo de cambio, la detracción, la percepción y la retención se calculan en soles. Las cuotas al crédito suman a lo más
el neto pendiente (total − detracción − retención). El PDF muestra las leyendas de cada operación. La boleta no admite
estas operaciones. Fuera de alcance: detracciones 1002–1004 (transporte de carga y pasajeros, recursos hidrobiológicos).

**SIRE (L9).** `GET api/panel/ventas/exportar-sire` genera el archivo de reemplazo de la propuesta del RVIE: TXT UTF-8,
nombre `LE{RUC}{AAAAMM}00140400021{contenido}12.txt` y los campos 1 a 33 del Anexo 3 de la R.S. 112-2021/SUNAT
(aceptados y anulados; anulados en cero, notas de crédito en negativo con el comprobante que modifican). Se genera
por mes.

**Interfaz web.** Emitir guía con todos los grupos; Emitir comprobante (factura) con tipo de operación, detracción,
percepción, retención, tipo de cambio, factura de anticipo y anticipos a descontar (vista previa de cada importe y del
neto pendiente); detalle del comprobante con las leyendas; cuenta de detracciones en "Datos de la empresa".

Verificado el 20 nov 2026: compilación Release sin advertencias, 292 pruebas unitarias y 60 de integración correctas,
EF Core sin cambios de modelo pendientes (migración única `ModeloInicial`, 39 tablas); UI con 83 pruebas, `ng build`
dentro del presupuesto y pantallas revisadas en claro, oscuro y 320 px sin scroll horizontal, contra la API en memoria.
