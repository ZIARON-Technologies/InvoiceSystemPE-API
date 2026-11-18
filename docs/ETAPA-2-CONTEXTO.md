# Etapa 2: series, firma, envío a SUNAT y CDR

> **Estado: cerrada** el 13 nov 2026 (rama `feature/sunat-emision`, PR a `develop`). Solo queda la **prueba real en
> SUNAT beta** en la PC de Wilmer (F1, F2 y F4 en `docs/PENDIENTES.md`), que no bloquea la Etapa 3. Avance: sección 10.
> Plan general: `ziaron-foundation/13-billing/PLAN-FACTURACION.md`. Etapa anterior: `docs/ETAPA-1-CONTEXTO.md`.
> Etapa siguiente: `docs/ETAPA-3-CONTEXTO.md`.

## 1. Objetivo y entregable

Emitir una **factura o boleta firmada**, enviarla al servicio de SUNAT y guardar su respuesta (CDR), con numeración
**sin saltos ni duplicados** y reintentos automáticos si SUNAT no responde.

**Entregable:** primera factura y primera boleta **aceptadas en el ambiente beta** de SUNAT.

**Dentro:** series por empresa; firma XMLDSig; ZIP; cliente SOAP (`sendBill`, y `sendSummary` y `getStatus` listos
para la Etapa 3); lectura del CDR; traducción de los códigos de SUNAT a mensajes claros; estados del comprobante;
almacenamiento del XML y del CDR; reintentos desde el Worker; endpoints para emitir, listar, reenviar y descargar.

**Fuera (Etapa 3 en adelante):** notas de crédito y débito, resumen diario, comunicación de baja, consulta del CDR
de un comprobante ya enviado (`getStatusCdr`), PDF y QR, credenciales de producción en Key Vault y su pantalla.

## 2. Fuentes

| Fuente | Qué se tomó |
|---|---|
| Manual del programador de SUNAT (`cpe.sunat.gob.pe/sites/default/files/inline-files/manual_programador (1).pdf`, consultado el 12 nov 2026) | Operaciones del servicio web, WS-Security, nombres de archivo, rangos de códigos de retorno, estructura del CDR, direcciones de producción |
| "Pautas servicio BETA" (orientacion.sunat.gob.pe/12-pautas-servicio-beta) | Dirección del ambiente beta, usuario `RUC + MODDATOS` y clave `MODDATOS`; no exige un certificado registrado en SUNAT |
| Excel de reglas de validación (26.08.2026), hoja "Firma" | Reglas de la firma (errores 2076 a 2101): `ds:Signature` con `Id`, C14N, `Reference URI=""`, certificado en `X509Data` |
| Excel de reglas de validación, hoja "CódigosRetorno" | Los 2077 códigos y su descripción oficial (`InvoiceSystemPE.Sunat/Errores/Data/codigos-retorno.tsv`) |
| Greenter (biblioteca PHP de referencia para SUNAT) | Confirmación práctica del sobre SOAP y de la firma RSA-SHA1 |

## 3. Flujo de emisión

```
POST /api/comprobantes
  1. Idempotencia: si la claveIdempotencia ya existe, devuelve ese comprobante.
  2. Datos de entrada: tipo (01/03), serie activa, moneda, cliente (registrado, escrito o "Clientes varios"), ítems.
  3. Cálculo (CalculadoraComprobante, Etapa 1) con la tasa del IGV y el ICBPER de la configuración (Emision).
  4. Validación: ValidadorComprobante.Validar + ValidarCatalogosAsync (Etapa 1). Si falla → 400 por campo.
  5. Credenciales de la empresa (ICredencialesSunat). Si faltan → 409, sin gastar número.
  6. Transacción: toma el siguiente número de la serie, genera y firma el XML, guarda el comprobante
     (estado PendienteEnvio, hash y ruta del XML) y confirma. Si algo falla, el número no se gasta.
  7. Guarda el XML firmado en el almacenamiento.
  8. Envía a SUNAT (salvo enviarAhora = false) y responde 201 con el estado final.

Worker (cada 30 s)
  Busca pendientes, errores temporales cuyo próximo intento llegó y envíos interrumpidos, y los envía uno por uno.
```

### Numeración sin saltos ni duplicados

Para mostrar (pantallas, avisos, PDF), la API entrega `serieNumero` con el número a 8 dígitos: `F001-00000025`.
En el XML y en el nombre del archivo va sin ceros (`F001-25`): para SUNAT son el mismo comprobante y así ya se
acepta en beta. La búsqueda acepta las dos formas.

`IRepositorioSeries.TomarSiguienteNumeroAsync` ejecuta en SQL Server un único
`UPDATE Serie SET UltimoNumero = UltimoNumero + 1 OUTPUT inserted.UltimoNumero WHERE Id = …` dentro de la
transacción de la emisión:

- **Sin duplicados:** la fila de la serie queda bloqueada hasta confirmar; una segunda emisión simultánea espera y
  toma el número siguiente. Además, el índice único (`EmpresaId`, `TipoDocumento`, `Serie`, `Numero`) lo impide.
- **Sin saltos:** si la firma o el guardado fallan, la transacción se deshace y el número vuelve a estar libre.
- El número se toma **después** de validar: un comprobante con errores nunca gasta número.

Con el proveedor en memoria de las pruebas (sin SQL ni bloqueos) se suma sobre la entidad.

### Envío y estados

`IEnvioComprobantes.EnviarAsync` (lo usan la API y el Worker):

1. **Toma** el comprobante: lo pasa a `Enviado` y suma un intento. Si otro proceso lo cambió a la vez, `RowVersion`
   lo detecta y se detiene. Así la API y el Worker nunca envían el mismo comprobante dos veces.
2. Lee el XML firmado del almacenamiento. Si no está, lo vuelve a generar: sale idéntico (la firma RSA PKCS#1 v1.5 es
   determinista y el hash no depende del certificado).
3. Envía, guarda el CDR y registra una línea en `EnvioSunat`.

| Resultado de SUNAT | Estado | ¿Se reintenta solo? |
|---|---|---|
| CDR con código 0 y sin notas | `Aceptado` | — |
| CDR con código 0 y notas (4000 en adelante) | `AceptadoConObservaciones` | — |
| CDR o falla con código 2000–3999, o 1032 | `Rechazado` (el número queda usado: hay que emitir otro) | No |
| Falla 0101–1999 (credenciales, archivo, 1033 "ya registrado") | `ErrorEnvio` sin próximo intento | No: se corrige y se usa "Reenviar" |
| Sin conexión, tiempo agotado, HTTP sin sobre SOAP, 0100/0109/0130–0138/0140/0200–0254 | `ErrorEnvio` con próximo intento | Sí: a los 1, 2, 5, 10, 30 y luego cada 60 minutos, hasta 10 intentos |

Un envío que quedó en `Enviado` más de 10 minutos (el proceso se cayó) vuelve a la cola. Si SUNAT ya lo tenía,
responde 1033; resolverlo con `getStatusCdr` queda para la Etapa 3 (F3 en `docs/PENDIENTES.md`).

## 4. Firma

| Elemento | Valor | Por qué |
|---|---|---|
| Ubicación | `ext:UBLExtensions/ext:UBLExtension/ext:ExtensionContent/ds:Signature` | Hoja "Firma" |
| `ds:Signature/@Id` | `SignatureSP`, el mismo que referencia `cac:Signature` | ERR-2085 |
| Canonicalización | `http://www.w3.org/TR/2001/REC-xml-c14n-20010315` | Manual del programador |
| Firma | RSA-SHA1 (`xmldsig#rsa-sha1`) por defecto; SHA-256 configurable (`Sunat:AlgoritmoFirma`) | Es la de los ejemplos del manual y la que usa Greenter. Si SUNAT o la plataforma (por ejemplo, Linux con política que bloquee SHA-1) obligan a cambiar, basta la configuración |
| Referencia | `URI=""` con la transformación enveloped-signature | Firma de todo el documento |
| Certificado | `ds:KeyInfo/ds:X509Data/ds:X509Certificate` | ERR-2101 |
| Codificación | UTF-8 sin BOM; no se toca nada después de firmar | Manual del programador |

El **hash** del comprobante (para el PDF y el QR) es el `ds:DigestValue` en Base64. Se guarda en `CodigoHash`.

El XML firmado cumple los XSD oficiales (prueba `El_XML_firmado_sigue_cumpliendo_el_esquema_oficial`).

## 5. Servicio web

- **Direcciones** (`Sunat:UrlBeta`, `Sunat:UrlProduccion`): beta
  `https://e-beta.sunat.gob.pe/ol-ti-itcpfegem-beta/billService`; producción
  `https://e-factura.sunat.gob.pe/ol-ti-itcpfegem/billService`. Con `ModoEnvio = Ose` se usa `EmpresaCredencial.OseUrl`.
- **Sobre SOAP 1.1** armado a mano (sin WCF): cabecera WS-Security con `UsernameToken` (usuario `RUC + usuario SOL`,
  clave en texto) y los parámetros `fileName` / `contentFile` sin espacio de nombres. Cabecera HTTP
  `SOAPAction: "urn:sendBill"`.
- **ZIP:** un único XML con el mismo nombre que el ZIP (`20123456789-01-F001-1.zip` → `20123456789-01-F001-1.xml`).
  El manual del programador menciona una carpeta `dummy` dentro del ZIP; Greenter no la incluye. Se envía sin ella y se confirma en beta (F2 en `docs/PENDIENTES.md`).
- **Fallas SOAP:** el código va en `faultcode` (`soap-env:Client.0102`) o al inicio de `faultstring`. SUNAT las
  devuelve con HTTP 500 y un sobre válido.
- Tiempo máximo de espera: `Sunat:SegundosEspera` (60 s).

## 6. Credenciales y archivos

| Ambiente | Usuario SOL | Certificado |
|---|---|---|
| Beta (`Empresa.Ambiente = Beta`, por defecto) | `Sunat:Beta:UsuarioSol` y `Sunat:Beta:ClaveSol` en user-secrets o Key Vault | El de `Sunat:Beta:Certificado` (user-secrets) o, si no hay, uno **autofirmado por empresa** generado en memoria |
| Producción u OSE | `EmpresaCredencial.UsuarioSol` | Secretos cuyos nombres guarda `EmpresaCredencial`: `SecretoClaveSol`, `SecretoCertificado` (.pfx en Base64) y `SecretoCertificado + "-clave"` |

Los secretos se leen de la configuración: user-secrets en local y, en Azure, Key Vault con su proveedor de
configuración (Etapa 4). Nunca se guardan en la base de datos ni en el repositorio.

**Archivos** (`IAlmacenamientoArchivos`): carpeta local `Almacenamiento:RutaLocal` (por defecto
`%LOCALAPPDATA%\InvoiceSystemPE\archivos`, la misma para la API y el Worker). Rutas:
`RUC/AAAA/MM/RUC-TT-SERIE-NUMERO.xml` y `RUC/AAAA/MM/R-RUC-TT-SERIE-NUMERO.zip`. En Azure se reemplaza por Blob Storage.

## 7. Endpoints

| Endpoint | Permiso | Qué hace |
|---|---|---|
| `GET /api/series?tipoDocumento=` | `comprobantes.emitir` o `empresa.editar` | Series de la empresa |
| `GET /api/series/tipos-documento` | igual | Tipos con serie (01, 03, 07, 08) |
| `POST /api/series` | `empresa.editar` | Crea una serie (`ultimoNumero` para continuar la numeración de otro sistema) |
| `PUT /api/series/{tipo}/{codigo}/estado` | `empresa.editar` | Activa o desactiva (las series no se borran) |
| `POST /api/comprobantes` | `comprobantes.emitir` | Emite y envía. `fechaEmision` opcional (hasta 3 días atrás); factura con `formaPago` `Contado`/`Credito` y `cuotas` |
| `GET /api/comprobantes?tipoDocumento=&estado=&desde=&hasta=&buscar=&pagina=&tamano=` | `comprobantes.ver` | Lista; `buscar` acepta `F001-25`, documento o nombre del cliente |
| `GET /api/comprobantes/{id}` | `comprobantes.ver` | Detalle con ítems, cuotas, estado y observaciones |
| `POST /api/comprobantes/{id}/reenviar` | `comprobantes.emitir` | Reenvía uno con error de envío (409 si ya fue aceptado o rechazado) |
| `GET /api/comprobantes/{id}/xml`, `/cdr` | `comprobantes.ver` | Descarga el XML firmado o el CDR |
| `GET /api/clientes/consultar?tipoDocumento=&numero=` | `comprobantes.emitir` o `clientes.editar` | Completa el cliente al emitir: primero los clientes de la empresa, luego SUNAT (RUC) o RENIEC (DNI) con `IConsultaDocumentos` (Decolecta; sin token configurado solo busca en los clientes). 404 si no lo encuentra |

Emitir y reenviar tienen además su propia cuota: 30 por minuto por usuario (`RateLimit:OperacionesEmisionPorVentana`).

Ejemplo mínimo (factura al contado de S/ 118.00):

```json
{
  "tipoDocumento": "01",
  "serie": "F001",
  "cliente": { "tipoDocumento": "6", "numeroDocumento": "20131312955", "nombre": "Cliente Uno S.A.C." },
  "items": [ { "descripcion": "Pollo a la brasa", "cantidad": 2, "precioUnitario": 59.00 } ]
}
```

Boleta sin cliente (hasta S/ 700): `"tipoDocumento": "03"`, `"serie": "B001"` y sin `cliente`.

Un cliente escrito al emitir (con RUC, DNI u otro documento) **queda registrado** en la empresa, o se enlaza al que
ya tenía ese documento: la próxima vez se completa solo al escribir su número.

## 8. Configuración (appsettings, sin secretos)

| Sección | Clave | Valor |
|---|---|---|
| `Sunat` | `UrlBeta`, `UrlProduccion`, `SegundosEspera`, `AlgoritmoFirma` | Ver sección 5 |
| `Sunat:Beta` | `UsuarioSol`, `ClaveSol` | Solo user-secrets o Key Vault; no se versionan valores de acceso |
| `Sunat:Beta` | `Certificado`, `ClaveCertificado` | Opcionales, **solo en user-secrets** |
| `Emision` | `PorcentajeIgv` (18), `IcbperPorBolsa` (0.50), `MontoBoletaRequiereCliente` (700), `IntentosMaximos` (10), `LoteWorker` (20), `MinutosEntreIntentos` (opcional) | Parámetros de la norma y de los reintentos |
| `Almacenamiento` | `RutaLocal` | Vacío = carpeta por defecto |

El Worker usa los mismos user-secrets que la WebAPI (mismo `UserSecretsId`).

## 9. Cómo probar contra SUNAT beta

Ni el entorno de desarrollo en la nube ni la máquina virtual pueden llegar a `e-beta.sunat.gob.pe` (lo bloquea la
lista de sitios permitidos), así que la prueba real se hace en la PC de Wilmer:

1. `dotnet run --project InvoiceSystemPE.WebAPI` y entrar a `/swagger` con un usuario que tenga una empresa.
2. `POST /api/series` con `{ "tipoDocumento": "01", "codigo": "F001" }` y con `{ "tipoDocumento": "03", "codigo": "B001" }`.
3. `POST /api/comprobantes` con el ejemplo de la sección 7. El estado esperado es `Aceptado`.
4. Repetir con una boleta sin cliente.
5. Descargar el XML y el CDR (`GET /api/comprobantes/{id}/xml` y `/cdr`) y revisar el mensaje del CDR.
6. Si SUNAT rechaza, el mensaje y el código quedan en `sunatMensaje` / `sunatCodigo`; anotarlo en `docs/PENDIENTES.md`.
7. Opcional: emitir con `"enviarAhora": false` y arrancar `dotnet run --project InvoiceSystemPE.Worker` para ver
   que lo envía solo.

Qué confirma esta prueba: B7 (certificado autofirmado), B10 (tasa 0.00 en exonerado e inafecto), B11 (boleta sin
cliente con tipo 0 y "-"), B6 (boleta individual con `sendBill`) y el algoritmo de firma.

## 10. Avance

| Parte | Estado | Dónde |
|---|---|---|
| Series (crear, listar, activar/desactivar) | **Hecho** | `Application/Series`, `SeriesController` |
| Numeración en transacción con bloqueo | **Hecho** (falta probarlo en SQL Server) | `SeriesRepository.TomarSiguienteNumeroAsync` |
| Firma XMLDSig y hash | **Hecho** | `Sunat/Signing/FirmadorXml.cs` |
| ZIP, cliente SOAP y lectura del CDR | **Hecho** | `Sunat/Packaging`, `Sunat/Client`, `Sunat/Cdr` |
| Códigos de retorno y mensajes claros | **Hecho** | `Sunat/Errores/CodigosRetornoSunat.cs` |
| Credenciales beta y producción (desde la configuración) | **Hecho** | `Infrastructure/Secrets` |
| Almacenamiento local de XML y CDR | **Hecho** | `Infrastructure/Storage` |
| Emitir, listar, detalle, reenviar, descargar | **Hecho** | `Application/Comprobantes`, `ComprobantesController` |
| Reintentos en el Worker | **Hecho** | `Worker/Jobs/SunatDispatchJob.cs` |
| Fecha de emisión anterior (hasta 3 días) y factura al crédito con cuotas | **Hecho** | `ComprobantesService`, `OpcionesEmision` |
| Consulta de RUC y DNI al emitir (clientes de la empresa, luego Decolecta) | **Hecho** (falta el token, F10) | `Application/Clientes`, `Infrastructure/ConsultaDocumentos` |
| Panel: Emitir, lista de facturas y boletas, detalle, reenviar, descargas, series | **Hecho** | `InvoiceSystemPE-UI` |
| Primera factura y boleta aceptadas en beta | **Pendiente**: prueba en la PC de Wilmer (sección 9). No bloquea la Etapa 3 | |

Pruebas: 201 unitarias y 50 de integración (firma válida y conforme al XSD, numeración, idempotencia, errores,
reenvío, Worker, descargas, fecha anterior y crédito, con SUNAT simulado).