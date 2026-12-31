# Etapa 8 — Contrato GRE para integración

Este documento centraliza el contrato implementado para Guías de Remisión Electrónicas (GRE). Debe leerse antes de implementar la interfaz web o modificar la integración SUNAT.

## Alcance

- GRE remitente: tipo `09`, serie `T###`.
- GRE transportista: tipo `31`, serie `V###`.
- Transporte terrestre. GRE por evento queda fuera de alcance.
- La GRE se crea en borrador, se firma y se envía mediante el Worker o la acción manual. SUNAT responde un ticket y luego se consulta su CDR.

## Contrato REST SUNAT

Fuentes locales:

- `docs/sunat/fuentes/Manual_URL_GRE.xlsx`
- `docs/sunat/fuentes/ValidacionesGREv20261106_publicacion_v1.0.xlsx`
- `C:\Users\wilme\Downloads\Manual_Servicios_GRE.pdf` (manual de autenticación y errores)

Las URL se leen desde `Sunat:Gre` en `appsettings.json`; credenciales sensibles van por User Secrets o Key Vault, nunca en el código o repositorio.

### Token OAuth

`POST https://api-security.sunat.gob.pe/v1/clientessol/{clientId}/oauth2/token/`

Body `application/x-www-form-urlencoded`:

- `grant_type=password`
- `scope=https://api-cpe.sunat.gob.pe`
- `client_id` y `client_secret` de la aplicación registrada en SOL.
- `username`: RUC + usuario SOL.
- `password`: clave SOL.

### Envío GRE

`POST https://api-cpe.sunat.gob.pe/v1/contribuyente/gem/documents/{ruc}-{type}-{series}-{number}`

Cabecera: `Authorization: Bearer {token}`.

Body JSON:

```json
{
  "archivo": {
    "fileNom": "20123456789-09-T001-1.zip",
    "arcGreZip": "ZIP_EN_BASE64",
    "hashZip": "SHA256_DEL_ZIP_EN_BASE64"
  }
}
```

La respuesta exitosa contiene `numTicket`. No se debe reenviar una GRE que ya tenga ticket.

### Consulta CDR

`GET https://api-cpe.sunat.gob.pe/v1/contribuyente/gem/documents/submissions/{ticket}`

Resultados relevantes:

- `codRespuesta=98`: SUNAT sigue procesando; se reintenta la consulta.
- `codRespuesta=0`: aceptado; `arcCdr` contiene el ZIP Base64.
- `codRespuesta=99`: error; puede traer detalle y CDR.

El backend descomprime e interpreta el XML del CDR para diferenciar aceptada, aceptada con observaciones y rechazada.

## Backend interno

Controlador interno protegido por sesión y permisos:

- `POST /api/despatch-advices`
- `GET /api/despatch-advices`
- `GET /api/despatch-advices/{id}`
- `POST /api/despatch-advices/{id}/send`
- `GET /api/despatch-advices/{id}/xml`
- `GET /api/despatch-advices/{id}/cdr`
- `GET /api/despatch-advices/{id}/pdf?format=A4|Ticket`

API pública para integradores, mediante `X-Api-Key` y aislada a la empresa de la clave:

- `POST /api/v1/despatch-advices`
- `GET /api/v1/despatch-advices/{id}`
- `POST /api/v1/despatch-advices/{id}/send`
- `GET /api/v1/despatch-advices/{id}/xml`
- `GET /api/v1/despatch-advices/{id}/cdr`
- `GET /api/v1/despatch-advices/{id}/pdf?format=A4|Ticket`

## Contrato de `DespatchAdviceData` (GRE 2.0)

Los grupos que no aplican van en `null`. Los errores de campo llegan con la ruta en camelCase: `recipient.name`,
`transportista.ruc`, `driver.licencia`, `partida.codigoEstablecimiento`, `items[0].quantity`,
`documents[1].number`.

```json
{
  "tipo": "Remitente | Transportista",
  "serie": "T001",
  "fechaInicioTraslado": "2027-01-15",
  "motivoTraslado": "01",            // catálogo 20; solo remitente
  "descripcionMotivo": null,         // obligatorio con el motivo 13 (hasta 100)
  "modalidadTransporte": "01",       // catálogo 18; solo remitente
  "vehiculoM1L": false,              // auto o moto: sin vehículo, conductor ni transportista
  "observaciones": null,             // hasta 250
  "destinatario": { "documentType": "6", "documentNumber": "20100070970", "nombre": "…" },
  "proveedor": null,                 // motivos 02 y 07
  "comprador": null,                 // motivo 03
  "remitente": null,                 // GRE transportista
  "freightPayer": null,              // GRE transportista: "Sender" | "ThirdParty"
  "pagador": null,                   // si paga un tercero
  "partida": { "ubigeo": "150101", "direccion": "…", "codigoEstablecimiento": null },
  "llegada": { "ubigeo": "070101", "direccion": "…", "codigoEstablecimiento": null },
  "transportista": { "ruc": "…", "legalName": "…", "mtcRecord": null },
  "mtcRecord": null,               // GRE transportista: MTC de la empresa
  "vehiculoPlaca": "ABC123",
  "conductor": { "documentType": "1", "documentNumber": "…", "nombres": "…", "apellidos": "…", "licencia": "Q12345678" },
  "documentos": [ { "documentType": "01", "numero": "F001-123", "rucEmisor": "20…" } ],
  "items": [ { "codigo": null, "descripcion": "…", "unidadMedida": "NIU", "cantidad": 10 } ],
  "pesoBruto": 250.5,
  "unidadPeso": "KGM",
  "idempotencyKey": "…"
}
```

El peso no se infiere sumando cantidades: los ítems pueden estar en unidades distintas a kilogramos. Si llega una
clave de idempotencia ya usada, la API devuelve la guía registrada con ella (no crea otra ni consume otro número).

Reglas que valida la API (`DespatchAdviceRules`; mismos mensajes en la UI):

| Caso | Exige |
|---|---|
| GRE remitente (09) | Motivo del catálogo 20 y modalidad del catálogo 18 (`01` público, `02` privado) |
| Motivos `08`, `09` y `19` | No disponibles: exigen DAM o declaración simplificada (fuera de alcance) |
| Motivos `02` y `07` | Proveedor; el destinatario es la propia empresa (no se envía) |
| Motivo `03` | Comprador (venta con entrega a terceros) |
| Motivo `04` | Código de establecimiento SUNAT de partida y llegada (4 dígitos); destinatario = la empresa |
| Motivo `13` | Descripción del motivo |
| Motivo `18` | Destinatario = la empresa (emisor itinerante) |
| Remitente + público (`01`), sin M1/L | RUC (distinto al de la empresa) y razón social del transportista; MTC opcional |
| Remitente + privado (`02`), sin M1/L, y GRE transportista | Placa (6 a 8), conductor (tipo y número de documento, nombres, apellidos) y licencia (9 a 10) |
| GRE transportista (31) | Remitente, quién paga el flete (y sus datos si es un tercero) |
| Documentos relacionados | Hasta 10, tipo del catálogo 61 admitido para el tipo de guía; comprobantes y guías con `SERIE-NÚMERO` y RUC del emisor; sin repetir |
| Siempre | Destinatario cuando corresponde, direcciones y ubigeos existentes de partida y llegada, al menos un bien con cantidad > 0, peso bruto > 0 en `KGM` o `TNE`, inicio del traslado desde hoy |

La GRE transportista no lleva motivo ni modalidad. Las series se crean en "Series y numeración" con los tipos `09`
(`T###`) y `31` (`V###`).

## XML (GRE 2.0)

`DespatchAdviceXmlBuilder` sigue el orden de `UBL-DespatchAdvice-2.1.xsd` y la hoja `ValidacionesGREv20261106`:
`IssueDate`/`IssueTime`, `Note` (observaciones), `cac:Signature`, documentos relacionados
(`AdditionalDocumentReference` con `schemeID` del emisor), `DespatchSupplierParty` (emisor), `DeliveryCustomerParty`
(destinatario), `SellerSupplierParty` (proveedor), `BuyerCustomerParty` (comprador), `Shipment` con motivo
(`HandlingCode` + `HandlingInstructions` para `13`), peso, `SpecialInstructions` (M1/L y pagador del flete),
`ShipmentStage` (modalidad, `TransitPeriod`, `CarrierParty` con MTC, `DriverPerson` con `JobTitle` Principal y
licencia), `Delivery` (llegada con ubigeo y establecimiento `AddressTypeCode`), `Despatch` (partida y, en la GRE 31,
`DespatchParty` remitente), `TransportEquipment` (placa) y `DespatchLine` con unidad del catálogo. Las pruebas
`DespatchAdviceXmlBuilderTests` validan cinco escenarios contra el XSD oficial. La constancia de SUNAT trae el enlace
de consulta (`DocumentDescription`), que se guarda en `QrLink` y va en el QR del PDF.

## Detalle que devuelve la API

`DespatchAdviceDetail` devuelve los mismos grupos que se enviaron, más `number`, `issueDate`, `status`,
`sunatCode`, `sunatMessage`, `submissionDate`, `hasXml`, `hasCdr` y `qrLink`.

## Interfaz web (InvoiceSystemPE-UI)

- **Ventas → Guías de remisión → Emitir guía** (`/sales/issue-despatch-advice`, permiso `documents.emitir`): elige
  remitente o transportista, serie (con el siguiente número), fecha, motivo (sin los que exigen DAM) y modalidad
  (catálogos 20 y 18), vehículo M1/L, quién paga el flete y registro MTC (GRE 31). Muestra solo las partes que pide
  el motivo (destinatario, proveedor, comprador, remitente, pagador; se buscan por documento), partida (propone la
  dirección fiscal y el establecimiento 0000) y llegada con ubigeo y, en el motivo 04, el código de establecimiento;
  transportista o vehículo y conductor (nombres y apellidos por separado), documentos relacionados (catálogo 61),
  bienes, peso y observaciones. Al confirmar hace `POST api/despatchAdvices-remision` y en seguida `POST …/{id}/enviar`; si
  el envío falla, la guía queda registrada y se envía después desde el detalle.
- **Guías emitidas** (`/sales/despatch-advices`, permiso `documents.ver`): búsqueda, filtros por tipo, estado y fechas, y
  detalle con todas las partes, recorrido, transporte, documentos relacionados, enviar o consultar a SUNAT, PDF A4 y
  ticket, XML y CDR.

## Archivos y representación impresa

El backend conserva XML firmado y CDR en `IFileStorage`. También genera PDF A4 o ticket de 80 mm con QR, hash, traslado, peso e ítems. La UI solo descarga o imprime el PDF; no construye documentos tributarios localmente.

## Pendiente antes del envío real

El XML está completo según el XSD y las reglas publicadas (L1 y L2 de `docs/PENDIENTES.md`, resueltos el 20 nov
2026). Falta la validación con SFS y SUNAT con credenciales reales (Etapa 9).

## Pruebas externas diferidas

SUNAT no ofrece beta remota GRE. Antes de producción se requiere validación con SFS/SUNAT y credenciales reales de un emisor habilitado (Etapa 9). El XML ya se valida en las pruebas automáticas contra `UBL-DespatchAdvice-2.1.xsd` del paquete de esquemas de SUNAT; las reglas de negocio de la hoja `ValidacionesGREv20261106` se confirmarán en esa validación.