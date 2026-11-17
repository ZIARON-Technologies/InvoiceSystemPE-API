# Etapa 3: notas, comunicación de baja, resumen diario y PDF

> **Estado: integrada en `develop`** (PR #7). Implementación cerrada en código; las validaciones manuales, visuales y en SUNAT beta se difirieron para la validación integral posterior.
> Plan general: `ziaron-foundation/13-billing/PLAN-FACTURACION.md`. Etapa anterior: `docs/ETAPA-2-CONTEXTO.md`.
> Pendientes y dudas: `docs/PENDIENTES.md`. Avance de esta etapa: sección 9 de este archivo (mantenerla al día).

## 1. Objetivo y entregable

Completar el ciclo de vida de un comprobante: **corregirlo** (nota de crédito o débito), **anularlo** (comunicación
de baja para facturas, resumen diario para boletas) y **entregarlo** (PDF A4 y ticket de 80 mm con QR).

**Entregable:** en beta, emitir una factura y una boleta, corregirlas con una nota de crédito, anular una factura con
comunicación de baja y una boleta con resumen diario, y descargar el PDF de cada una.

## 2. Lo que ya existe y NO se vuelve a hacer

La Etapa 3 se apoya en lo hecho. Antes de crear algo, buscar si ya está:

| Ya hecho | Dónde | Cómo se usa en la Etapa 3 |
|---|---|---|
| Cálculo de totales, monto en letras, IGV 18%, ICBPER, exonerado/inafecto | `Domain/Calculo/CalculadoraComprobante` | Las notas usan el mismo cálculo (no duplicar) |
| Validador previo al envío y validación de catálogos | `Domain/Validacion/ValidadorComprobante` | Agregar las reglas de notas en el mismo validador o en uno hermano que lo reutilice |
| XML UBL 2.1 de factura y boleta, validado contra los XSD | `Sunat/Ubl/FacturaBoletaXmlBuilder` | Extraer lo común (emisor, cliente, totales, líneas) para `CreditNote` y `DebitNote`; no copiar y pegar |
| Firma XMLDSig, hash, ZIP | `Sunat/Signing/FirmadorXml`, `Sunat/Packaging/ArchivoZip` | Sirven igual para notas, resumen y baja |
| Cliente SOAP con `sendBill`, **`sendSummary` y `getStatus` ya escritos** (sin uso todavía) | `Sunat/Client/ClienteSoapSunat` | Usarlos; falta exponerlos en `IServicioSunat` y leer el ticket y el CDR del lote |
| Códigos de retorno (2077) y mensajes claros | `Sunat/Errores/CodigosRetornoSunat` | Mismos mensajes para notas, resumen y baja |
| Emisión: idempotencia (`claveIdempotencia`), numeración sin saltos (`IRepositorioSeries.TomarSiguienteNumeroAsync` en la transacción), envío único con `RowVersion` (`IEnvioComprobantes`) | `Application/Comprobantes` | Las notas son comprobantes: se emiten por el **mismo** flujo (tipos 07 y 08) |
| Reintentos de `sendBill` con espera creciente | `Worker/Jobs/SunatDispatchJob` | Agregar ahí la consulta de tickets (no crear otro proceso) |
| Series por tipo (01, 03, 07, 08) y su pantalla | `Application/Series`, UI `/configuracion/series` | Las notas necesitan series propias (ver 4.1) |
| Fecha de emisión hasta 3 días atrás; factura al crédito con cuotas | `ComprobantesService`, `OpcionesEmision` | Igual en notas |
| Entidades y tablas `ResumenDiario`, `ResumenDiarioDetalle`, `ComunicacionBaja`, `ComunicacionBajaDetalle`, campos de nota en `Comprobante` (`DocumentoModificadoId`, `DocModificado*`, `Motivo*`), estado `Anulado`, `EstadoEnvioLote`, `RutaPdf` | `Domain/Entities`, `docs/MODELO-DATOS.md` | Ya existen: solo migración si hace falta un campo nuevo |
| Permisos `comprobantes.emitir`, `comprobantes.anular`, `comprobantes.ver` | `Common/Seguridad/Permisos.cs` | Notas = emitir; baja y anulación de boletas = anular |
| Catálogos 09 (motivos de nota de crédito), 10 (nota de débito), 19 (estado del ítem del resumen) cargados | Tablas `Catalogo`/`CatalogoItem` vía `ICatalogosSunat` | No escribir códigos sueltos: constantes nuevas en `Common/Catalogs/Codigos.cs` |
| UI: detalle de comprobante, semáforo (`vistaEstado()`), lista con filtros, `ConfirmService`, `AlertService`, `<app-date-picker>`, menú ya con "Notas de crédito", "Notas de débito" y "Resúmenes y bajas" (hoy "en construcción") | `InvoiceSystemPE-UI` | Llenar esas pantallas; no crear rutas nuevas si ya están en `menu.config.ts` |
| Proyecto `InvoiceSystemPE.Documents` con carpetas `Pdf` y `Qr` (vacías) | API | Ahí va el PDF y el QR |

## 3. Fuentes

- Excel de reglas de validación (26.08.2026), en `docs/sunat/fuentes/`: hojas **NotaCredito2_0**, **NotaDebito2_0**,
  **Resumen Diario1_1**, **Comunicación de Baja1_0**, "Catálogos", "CódigosRetorno" y "Control de Cambios".
  Generar `docs/sunat/REGLAS-NOTA-CREDITO.md`, `REGLAS-NOTA-DEBITO.md`, `REGLAS-RESUMEN-DIARIO.md` y
  `REGLAS-BAJA.md` como se hizo con `REGLAS-FACTURA.md` (solo los campos del alcance).
- XSD en `docs/sunat/fuentes/Archivos XSD - 2.1 (28.02.2022).zip`: `UBL-CreditNote-2.1`, `UBL-DebitNote-2.1` (2.1) y
  `UBLPE-SummaryDocuments-1.0`, `UBLPE-VoidedDocuments-1.0` (carpeta 2.0). Las pruebas validan contra ellos, igual que
  en la Etapa 1.
- Manual del programador (`docs/ETAPA-2-CONTEXTO.md`, sección 2): `sendSummary`, `getStatus` y `getStatusCdr`.
- Cambios que entran el **01/01/2027** para notas y resumen diario: `docs/CATALOGOS-SUNAT.md` ("Cambios que entran el
  01/01/2027"). El producto sale en 2027: aplicar siempre las reglas nuevas.
- Greenter (PHP) como referencia práctica de XML reales de notas, resumen y baja (solo para comparar).

## 4. Alcance

### 4.1 Nota de crédito (07) y nota de débito (08)

- Se emiten **desde un comprobante aceptado** (factura o boleta). La nota modifica **un solo** documento (ERR-3261 desde
  2027) y no puede superar sus montos (ERR-3503).
- Motivo del catálogo 09 (crédito) o 10 (débito) y una descripción (sustento). Desde 2027: motivo 13 "Penalidades" en
  débito solo para operaciones inafectas (ERR-3507); la descripción del motivo 03 de crédito cambia.
- **Serie:** la nota de una factura usa una serie que empieza con `F` y la de una boleta, con `B` (confirmar el formato
  exacto en las hojas de notas; hoy `ReglasSerie` valida la serie por tipo). Decidir si se reutiliza la serie del
  documento (por ejemplo `F001`) o una propia (`FC01`/`FD01`, `BC01`/`BD01`): anotar la decisión en PENDIENTES.
- Casos a cubrir: anulación total (motivo 01, copia los ítems), corrección de descripción (03), descuento global (04),
  devolución total o parcial (06/07), disminución en el valor (09). En débito: intereses (01) y aumento en el valor (02).
  Motivo 13 de crédito (corrección de monto o fechas de cuotas) solo si la factura es al crédito.
- **Envío:** las notas de factura con `sendBill`; las de boleta, igual que las boletas (ver 4.3).
- **Efecto en el documento modificado:** una nota de crédito por anulación (01, 02, 06) no cambia el estado del
  original a `Anulado` en SUNAT, pero en el panel conviene mostrar "Con nota de crédito" en el detalle.

### 4.2 Comunicación de baja (facturas y sus notas)

- Anula facturas (y notas asociadas a facturas) **aceptadas**, con su motivo. Identificador `RA-AAAAMMDD-n`.
- Plazo: confirmar el vigente para 2027 (B8 en PENDIENTES). Validar el plazo antes de enviar y explicarlo en claro.
- `sendSummary` devuelve un **ticket**; el resultado se consulta con `getStatus` (el Worker lo hace).
- Si SUNAT la acepta: el comprobante pasa a `Anulado`. Si la rechaza: queda como estaba y se muestra el motivo.
- Una factura con nota de crédito asociada o con estado que no lo permita no se anula: mensaje claro.

### 4.3 Resumen diario (boletas y sus notas)

Decisión ya tomada en la Etapa 2 (B6): **las boletas se envían una por una con `sendBill`**. Por eso el resumen diario
se usa para:

1. **Anular boletas** (y notas de boletas) ya aceptadas: ítem con estado 3 del catálogo 19.
2. **(Opcional, decidir)** enviar por resumen las boletas que no se pudieron enviar con `sendBill`. Si no se hace,
   anotarlo en PENDIENTES como descartado.

- Identificador `RC-AAAAMMDD-n`; un resumen por fecha de emisión de las boletas (`FechaReferencia`).
- Reglas 2027 del resumen (gratuitas 06–09 en el catálogo 11, tasa del IGV, nombre del adquiriente):
  `docs/CATALOGOS-SUNAT.md`.
- Revisar F12 (una boleta con fecha anterior y número mayor) contra las reglas del resumen.
- `sendSummary` + ticket + `getStatus`, como la baja. Al aceptarse, la boleta pasa a `Anulado`.

### 4.4 Tickets y CDR pendientes (Worker)

- En `SunatDispatchJob`: consultar los tickets de resúmenes y bajas en `Enviado` (`getStatus`), con espera creciente
  (`IntentosConsulta`, `ProximoIntento`). Código 98 = en proceso (volver a consultar), 0 = aceptado, 99 = con errores
  (leer el CDR). Confirmar los códigos en el manual.
- Generar y enviar automáticamente las bajas y resúmenes **solicitados** desde el panel (no hace falta que el usuario
  "arme" el lote: pide anular y el sistema agrupa por fecha).
- **F3:** si un `sendBill` devuelve 1033 (ya registrado), consultar el CDR con `getStatusCdr` (solo producción; en beta
  queda como está). Exponerlo en `IServicioSunat`.

### 4.5 PDF A4 y ticket de 80 mm

- Representación impresa con: datos del emisor (y **logo** si `Empresa.LogoRuta` existe), tipo y número
  ("Factura electrónica F001-00000025", nombres de `ReglasSerie.TiposDocumento`), cliente, ítems, totales, monto en
  letras, forma de pago y cuotas, **hash** (`CodigoHash`) y **QR**.
- Contenido del QR (formato habitual de SUNAT, confirmar): `RUC|TIPO|SERIE|NUMERO|IGV|TOTAL|FECHA|TIPODOCCLIENTE|NUMDOCCLIENTE|HASH|`.
- Leyenda "Representación impresa de la Factura electrónica…" y dónde consultarla.
- Librerías propuestas (verificar licencia y versión vigente antes de agregarlas): **QuestPDF** (licencia Community
  gratuita bajo cierto nivel de ingresos: revisar y anotar en PENDIENTES) y **QRCoder** (MIT).
- Generar al pedirlo (`GET /api/comprobantes/{id}/pdf?formato=a4|ticket`) y guardar en `RutaPdf` con
  `IAlmacenamientoArchivos` (o regenerar siempre: decidir). Nada de rutas fijas en disco.
- Subir el logo de la empresa (`POST /api/empresas/actual/logo`, imagen pequeña, validada) puede entrar aquí si es
  sencillo; si no, queda para la configuración guiada (Etapa 5).

### 4.6 Panel (InvoiceSystemPE-UI)

- **Detalle del comprobante** (`<app-comprobante-detalle>`): botones "Emitir nota de crédito", "Emitir nota de débito",
  "Anular" (permiso `comprobantes.anular`), "PDF A4", "Ticket" e "Imprimir". Todo proceso se confirma con
  `ConfirmService.preguntar()` (regla del usuario).
- **Emitir nota:** reutilizar la pantalla de Emitir (o un modo de ella) con el documento modificado ya cargado, el
  motivo (lista del catálogo) y el sustento. Mismas reglas de teclado y formato de montos.
- **Listas** "Notas de crédito" y "Notas de débito" (rutas ya en el menú): misma pantalla que facturas y boletas,
  filtrada por tipo, con el documento modificado visible. Renombrar en el menú a "Notas de crédito electrónicas" y
  "Notas de débito electrónicas" (regla de nombres).
- **Resúmenes y bajas** (`/ventas/resumenes`): lista de lotes con su estado, ticket, fecha, comprobantes incluidos y
  mensaje de SUNAT; reconsultar un ticket.
- Tras emitir, el resultado ofrece "Descargar PDF" e "Imprimir ticket".
- Fechas siempre con `<app-date-picker>`; mensajes con `AlertService`/`ToastService`; textos en lenguaje claro.

### 4.7 Fuera de esta etapa

API keys y API pública, productos, credenciales de producción en Key Vault, suscripciones (Etapa 4); configuración
guiada, compartir por WhatsApp o correo, exportar a Excel, panel con datos reales (Etapa 5); Azure y correo
(Etapa 6). Guía de remisión, retenciones, percepciones, detracciones y anticipos: después del MVP.

## 5. Endpoints propuestos

| Endpoint | Permiso | Qué hace |
|---|---|---|
| `POST /api/comprobantes` con `tipoDocumento` `07`/`08` y `documentoModificado` (`idPublico`), `motivo`, `sustento` | `comprobantes.emitir` | Emite una nota por el mismo flujo de factura y boleta |
| `GET /api/comprobantes/{id}/notas` | `comprobantes.ver` | Notas de un comprobante |
| `POST /api/comprobantes/{id}/anular` con `motivo` | `comprobantes.anular` | Pide la anulación: baja (factura) o resumen (boleta). Responde 202 con el lote |
| `GET /api/lotes?tipo=resumen|baja&estado=&desde=&hasta=` | `comprobantes.ver` | Lista de resúmenes y bajas |
| `GET /api/lotes/{id}`, `POST /api/lotes/{id}/consultar`, `GET /api/lotes/{id}/xml`, `/cdr` | `comprobantes.ver` / `comprobantes.anular` | Detalle, reconsultar ticket y descargas |
| `GET /api/comprobantes/{id}/pdf?formato=a4|ticket` | `comprobantes.ver` | PDF |

Los nombres son una propuesta: ajustarlos a las convenciones de los controladores existentes y documentarlos con `///`.

## 6. Orden de trabajo sugerido

1. Reglas de SUNAT en Markdown (sección 3) y constantes de catálogos 09, 10 y 19.
2. Dominio: validación de notas (incluidas las reglas 2027) y cálculo con la calculadora existente. Pruebas unitarias.
3. XML de notas (refactor del builder común) + pruebas contra los XSD + firma.
4. Emisión de notas por el flujo actual + endpoints + pruebas de integración (SUNAT simulado).
5. Comunicación de baja y resumen diario: XML + XSD, `sendSummary`, `getStatus`, Worker, estados. Pruebas.
6. PDF A4 y ticket con QR. Pruebas (que se genere, que el QR tenga el contenido correcto).
7. Panel: detalle con acciones, emitir nota, listas de notas, resúmenes y bajas, PDF. Capturas en claro, oscuro y
   celular (320 px, sin scroll horizontal).
8. Documentación: este archivo (sección 9), `PENDIENTES.md`, `README.md`, `CLAUDE.md` de ambos repos.
9. Prueba real en beta en la PC de Wilmer (el entorno en la nube no llega a SUNAT): pasos como en
   `docs/ETAPA-2-CONTEXTO.md`, sección 9.

## 7. Dudas abiertas para esta etapa

| # | Duda | Dónde confirmar |
|---|---|---|
| G1 | Formato de la serie de las notas (¿`F001` o `FC01`?) y si una nota de boleta puede ir por `sendBill` | Hojas NotaCredito2_0 / NotaDebito2_0 y prueba en beta |
| G2 | Plazo de la comunicación de baja y del resumen diario para 2027 (B8) | Parámetros del Excel y norma vigente |
| G3 | Códigos de estado de `getStatus` (98, 99, 0) y si beta los devuelve igual | Manual del programador y prueba en beta |
| G4 | Contenido exacto del QR y leyendas obligatorias del PDF | Reglamento de Comprobantes de Pago y guías de SUNAT |
| G5 | Licencia de QuestPDF para el uso comercial de ZIARON | Sitio oficial de QuestPDF |
| G6 | ¿Enviar por resumen diario las boletas que no pasaron con `sendBill`? | Decisión de Wilmer |

Al resolver cada una, pasarla a `docs/PENDIENTES.md` con su fuente.

## 8. Criterios de cierre

- Pruebas unitarias e integración en verde (última ejecución: **204 unitarias + 50 integración** en la API; **66** en la UI).
- XML de notas, resumen y baja válidos contra los XSD.
- `dotnet build` sin advertencias nuevas; `ng build` sin errores ni avisos de presupuesto; `ng test` en verde.
- Capturas de las pantallas nuevas en claro, oscuro y celular.
- Prueba en beta hecha por Wilmer (o anotada como pendiente en PENDIENTES con los pasos).

## 9. Avance

| Parte | Estado |
|---|---|
| Reglas en Markdown y constantes de catálogos | Hecho: reglas Markdown, catálogos y validación 2027 incorporados |
| Notas de crédito y débito (dominio, XML, emisión, endpoints) | Implementado en código: dominio, XML, emisión, listas, flujo visual desde el comprobante origen y selector catálogo 09/10; quedan pruebas diferidas |
| Comunicación de baja | Implementado en código: XML RA, persistencia, endpoint y procesamiento por Worker; falta validación contra XSD/beta y capturas |
| Resumen diario (anulación de boletas) | Implementado en código: XML RC, persistencia, endpoint y procesamiento por Worker; falta validación contra XSD/beta y capturas |
| Tickets en el Worker y `getStatusCdr` (F3) | Hecho en código: Worker consulta tickets y el caso 1033 consulta CDR en producción |
| PDF A4 y ticket con QR | Hecho en código: QuestPDF y QR; pendiente validación visual con datos beta |
| Panel: acciones en el detalle, emitir nota, listas, resúmenes y bajas, PDF | Implementado en código: listas, nota desde origen, anulación con motivo y confirmación, resúmenes/bajas, PDF A4/ticket; faltan pruebas UI manuales y capturas |
| Prueba en beta | Pendiente |
