# Emisión electrónica SUNAT: referencia técnica

Reglas, formatos y decisiones vigentes de factura, boleta, notas, baja, resumen diario y PDF. Consolida los
antiguos contextos de las etapas 1 a 3; lo pendiente o por confirmar está en `PENDIENTES.md`. Reglas oficiales
resumidas por documento en `sunat/`.

## 1. Factura y boleta: XML, formatos y cálculo

### 1.1 Estructura del XML (orden de los elementos)

Raíz `Invoice` (la boleta también usa `Invoice`; cambia `InvoiceTypeCode` a `03`).

| # | Elemento | Contenido |
|---|---|---|
| 1 | `ext:UBLExtensions` | Contenedor de la firma digital |
| 2 | `cbc:UBLVersionID` | `2.1` |
| 3 | `cbc:CustomizationID` | `2.0` |
| 4 | `cbc:ID` | `F001-123` (serie-número, el número sin ceros a la izquierda obligatorios) |
| 5 | `cbc:IssueDate`, `cbc:IssueTime` | Fecha `AAAA-MM-DD` y hora `HH:MM:SS` de Perú |
| 6 | `cbc:DueDate` | Fecha de vencimiento (opcional, solo factura) |
| 7 | `cbc:InvoiceTypeCode` | `01` o `03`; atributo `listID` = tipo de operación (catálogo 51, `0101`) |
| 8 | `cbc:Note` | Leyendas; `languageLocaleID="1000"` = monto en letras |
| 9 | `cbc:DocumentCurrencyCode` | `PEN` / `USD` |
| 10 | `cac:Signature` | Referencia a la firma (`SignatureSP`) |
| 11 | `cac:AccountingSupplierParty` | Emisor: RUC (`schemeID="6"`), nombre comercial, razón social, domicilio fiscal, código de establecimiento (`0000`) |
| 12 | `cac:AccountingCustomerParty` | Cliente: tipo (`schemeID`, catálogo 06) y número de documento, nombre, dirección |
| 13 | `cac:PaymentTerms` | Forma de pago (**solo factura**), ver sección 6 |
| 14 | `cac:AllowanceCharge` | Descuentos y cargos globales (catálogo 53) |
| 15 | `cac:TaxTotal` | Total de tributos y un `cac:TaxSubtotal` por cada tributo |
| 16 | `cac:LegalMonetaryTotal` | Totales del comprobante |
| 17 | `cac:InvoiceLine` (1..n) | Ítems |

Dentro de cada `cac:InvoiceLine`: `cbc:ID` (orden), `cbc:InvoicedQuantity` (+ `unitCode`),
`cbc:LineExtensionAmount` (valor de venta), `cac:PricingReference` (precio unitario con IGV, tipo
`01`; o valor referencial, tipo `02`, si es gratuito), `cac:AllowanceCharge` (descuento del ítem),
`cac:TaxTotal` (tributos del ítem), `cac:Item` (descripción, código interno, **código de producto
SUNAT**), `cac:Price` (valor unitario sin IGV).

El orden exacto lo exige el XSD: se confirma al validar contra `UBL-Invoice-2.1.xsd`.

**Nombres de archivo:** `RUC-TT-SSSS-NNNNNNNN.xml` dentro de un ZIP con el mismo nombre
(por ejemplo `20123456789-01-F001-123.xml`).

### 1.2 Formatos

| Dato | Formato |
|---|---|
| Serie de factura | `F` + 3 alfanuméricos (`[F][A-Z0-9]{3}`). Las series que empiezan con número son de contingencia: no se usan |
| Serie de boleta | `B` + 3 alfanuméricos (`[B][A-Z0-9]{3}`) |
| Número | 1 a 8 dígitos |
| Cantidad, valor unitario, precio unitario | Decimal positivo, hasta 12 enteros y **10 decimales** |
| Importes (valor de venta, tributos, totales) | Hasta 12 enteros y **2 decimales** |
| Tasa del tributo (`cbc:Percent`) | Hasta 3 enteros y 5 decimales |
| RUC | 11 dígitos · DNI: 8 dígitos · otros documentos: hasta 15 caracteres sin espacios |
| Nombre del cliente | 3 a 1500 caracteres, sin saltos de línea ni tabuladores |
| Descripción del ítem | Hasta 500 caracteres |
| Leyenda | 1 a 200 caracteres |
| Moneda | Todos los importes llevan `currencyID` igual a la moneda del comprobante (ERR-2071) |

### 1.3 Cálculo (cómo lo valida SUNAT)

Casi todas las validaciones de importes aceptan una **tolerancia de ± 1** (una unidad de la moneda).
Aun así, conviene calcular exacto para que el PDF, el XML y el resumen coincidan.

#### Por ítem

| Concepto | Regla | Código si falla |
|---|---|---|
| Valor de venta (`LineExtensionAmount`) | `valor unitario × cantidad − descuentos del ítem que afectan la base` (código 00) | 3271 |
| Base imponible del ítem (`TaxableAmount`) | Igual al valor de venta (si no hay ISC) | 3272 |
| IGV del ítem (`TaxAmount`) | `base × tasa`. Debe ser mayor a cero si es gravado y la base supera S/ 0.06 | 3103, 3111 |
| IGV en exonerado, inafecto y exportación | Siempre 0 | 3110 |
| Total de tributos del ítem | Suma de IGV, ISC, ICBPER y otros | 3292 |
| Precio unitario (`PriceTypeCode` 01) | `(valor de venta + tributos del ítem − descuentos que no afectan la base) ÷ cantidad` | 3270 |
| Valor unitario (`Price/PriceAmount`) | Mayor a cero, salvo en gratuitas, donde va **0** | 2369, 2640 |

Cada ítem lleva al menos un `TaxSubtotal` con uno de estos tributos: `1000` IGV, `9997` exonerado,
`9998` inafecto, `9996` gratuito, `9995` exportación (ERR-3105). El tributo depende de la afectación
(catálogo 07) y lleva su nombre y código internacional del catálogo 05 (ERR-3051, ERR-2377): están en
las columnas adicionales del catálogo 05 (`ICatalogosSunat.BuscarAsync("05", codigo)` → `Extras`).

**Operaciones gratuitas** (afectación 11–16, 21, 31–37): tributo `9996`; el valor unitario va en 0 y
el valor referencial va en `PricingReference` con tipo `02`. En las gratuitas *gravadas* (11–16) el IGV
se calcula e informa (ERR-3111), pero no se cobra ni entra al importe total.

**ICBPER** (bolsas plásticas, tributo `7152`): `cantidad de bolsas × monto unitario vigente`; no lleva
tasa porcentual. El monto unitario depende del año: hay que confirmarlo con la norma antes de fijarlo.

#### Totales del comprobante

| Total | Regla | Código |
|---|---|---|
| Gravado (`1000`, `TaxableAmount`) | Suma del valor de venta de ítems gravados − descuentos globales que afectan la base (02) + cargos globales que la afectan (49) | 3277 |
| IGV total | `base gravada × tasa` | 3291 |
| Exonerado (`9997`), inafecto (`9998`) | Suma del valor de venta de sus ítems | 3275, 3274 |
| Gratuito (`9996`) | Suma del valor de venta de los ítems gratuitos; su IGV se informa aparte | 3276, 3302 |
| ICBPER (`7152`) | Suma del ICBPER de los ítems | 3306 |
| Total de tributos (`TaxTotal/TaxAmount`) | Suma de IGV, IVAP, ISC, ICBPER y otros (no incluye el IGV de gratuitas) | 3294 |
| Total valor de venta (`LineExtensionAmount`) | Suma del valor de venta de ítems gravados, exonerados, inafectos y de exportación − descuentos globales (02) + cargos (49) | 3278 |
| Total precio de venta (`TaxInclusiveAmount`) | Total valor de venta + IGV + ISC + ICBPER + otros tributos | 3279 |
| Otros descuentos (`AllowanceTotalAmount`) | Descuentos que **no** afectan la base: de ítem (01) y globales (03) | 3300 |
| Otros cargos (`ChargeTotalAmount`) | Cargos que no afectan la base: de ítem (48) y globales (45, 46, 50) | 3301 |
| **Importe total** (`PayableAmount`) | Total precio de venta + otros cargos − otros descuentos − anticipos + redondeo | 3280 |
| Redondeo (`PayableRoundingAmount`) | Opcional; su valor absoluto no puede pasar de 1 | 3303 |

En **boleta** varias de estas validaciones son observación en vez de error (por ejemplo OBS-4290 y
OBS-4310), pero se calcula igual que en factura.

#### Tasa del IGV

SUNAT acepta **18%** y **10.5%** según la fecha de emisión. La de 10.5% solo vale si el emisor está en
el padrón correspondiente (OBS-4439). El motor de cálculo debe recibir la tasa como parámetro por
empresa y fecha, no tenerla fija en 18. Esto importa para el producto de restaurantes.
Pendiente de confirmar con la norma: a quiénes aplica el 10.5% y hasta cuándo.

#### Política de redondeo

1. Guardar cantidad y valor unitario con hasta 10 decimales.
2. Redondear a 2 decimales **por ítem** (valor de venta e IGV), con redondeo comercial (mitad hacia arriba).
3. Los totales son la **suma de los ítems ya redondeados**; el IGV total se recalcula sobre la base
   gravada total y debe quedar dentro de la tolerancia.
4. Como el usuario ingresa el **precio con IGV**, el valor unitario se obtiene dividiendo entre
   `1 + tasa`, y se verifica que al recomponer el precio no haya diferencias de céntimos.

### 1.4 Forma de pago (solo factura)

Obligatoria en factura desde 2022 (ERR-3244). Va en `cac:PaymentTerms` con `cbc:ID` = `FormaPago`:

- **Contado:** un bloque con `PaymentMeansID` = `Contado`.
- **Crédito:** un bloque con `PaymentMeansID` = `Credito` y `Amount` = monto neto pendiente de pago;
  más un bloque por cuota con `PaymentMeansID` = `Cuota001`, `Cuota002`…, su `Amount` y su
  `PaymentDueDate`.

Reglas: no puede haber Contado y Crédito a la vez (3247); si es crédito y el cliente tiene RUC, debe
haber al menos una cuota (3249); el monto pendiente y cada cuota no superan el importe total (3265,
3266); la suma de las cuotas es igual al monto pendiente (3319); la fecha de cada cuota es posterior a
la de emisión (3267).

La boleta no tiene forma de pago en sus reglas de validación.

### 1.5 Cliente

| Comprobante | Regla |
|---|---|
| Factura (venta interna `0101`) | El cliente debe tener **RUC** (tipo 6), de 11 dígitos (2800, 2017). SUNAT además verifica que el RUC exista (1083) |
| Boleta | Admite cualquier tipo de documento; sin identificar: tipo `0` y número `-` (por confirmar al validar) |
| Boleta por más de S/ 700 | Debe identificar al cliente con documento y nombre. **No está en el Excel**: es regla del Reglamento de Comprobantes de Pago; hay que confirmar el monto vigente e implementarla como validación propia |

### 1.6 Lo que cambia el 01/01/2027

- **Código de producto SUNAT:** opcional; si se envía y no es válido, rechazo (ERR-3496). Usar
  `IProductosSunat.EsValidoAsync` antes de generar el XML. Si el producto no tiene código, no se
  incluye la etiqueta `cac:CommodityClassification`.
- Notas de crédito y débito y resumen diario: `CATALOGOS-SUNAT.md`.

### 1.7 Decisiones del cálculo, el XML y el validador

#### Decisiones tomadas en el cálculo

- **Lo que paga el cliente manda.** El total del ítem es `precio con IGV × cantidad` redondeado a 2 decimales; el
  valor de venta se obtiene quitándole el IGV, y el IGV es la diferencia. Así el total nunca difiere en céntimos
  del precio que vio el cliente. La diferencia con `base × tasa` es de céntimos, muy por debajo de la tolerancia
  de SUNAT (± 1); hay una prueba con 60 ítems que lo verifica.
- **La tasa del IGV y el ICBPER por bolsa son parámetros** (`ParametrosCalculo`), no constantes: dependen de la
  empresa y de la fecha (dudas B1 y B3 de `PENDIENTES.md`).
- **Los descuentos se ingresan como porcentaje** (por ítem y global) y afectan la base imponible (códigos 00 y 02
  del catálogo 53). Con descuento global, el IGV se recalcula sobre la base ya descontada.
- **Operaciones gratuitas:** el precio ingresado es el valor referencial; el valor unitario va en 0, no se cobra,
  y en las gratuitas gravadas (11–16) el IGV se informa aparte (`IgvGratuito`).
- **No soportado todavía** (lanza error): IVAP (17), ISC y descuentos que no afectan la base (códigos 01 y 03).
  Exportación (40) se calcula como operación sin IGV, pero su XML queda fuera del MVP.
- **Monto en letras:** la moneda va siempre en plural ("UNO CON 00/100 SOLES"), como es habitual en los
  comprobantes peruanos.

#### Decisiones tomadas en el XML

- El generador recibe las entidades `Comprobante` (con sus ítems y cuotas) y `Empresa` ya calculadas; no consulta la
  base de datos. Una misma clase sirve para factura y boleta: ambas usan la raíz `Invoice`.
- El generador produce el XML **sin firma**: `ext:UBLExtensions/ext:UBLExtension/ext:ExtensionContent` queda vacío
  para el firmador, y `cac:Signature` ya referencia el identificador `SignatureSP`.
- La **forma de pago** solo va en factura. En crédito, el monto pendiente es la suma de las cuotas.
- En una **operación gratuita**, `ComprobanteItem.PrecioUnitario` guarda el valor referencial y `ValorUnitario`
  queda en 0. El IGV de las gratuitas gravadas va en su subtotal (tributo 9996), pero no suma al total de tributos.
- El **código de producto SUNAT** solo se incluye si el ítem lo tiene.
- No se envían los atributos opcionales (`listAgencyName`, `schemeURI`, etc.): si van mal SUNAT observa, y sin
  ellos no hay nada que observar.
- Que el XML cumpla el XSD **no garantiza** que SUNAT lo acepte: el XSD revisa la estructura, no las reglas de
  negocio. La confirmación real es el envío a beta.

#### Decisiones tomadas en el validador

- Tiene dos partes: `Validar` (formatos, coherencia de importes y reglas del comprobante; no usa la base de
  datos) y `ValidarCatalogosAsync` (tipo de operación, afectación del IGV vigente y código de producto SUNAT,
  contra las tablas maestras).
- **Devuelve todos los errores juntos**, cada uno con el campo en notación de la API (`cliente.numeroDocumento`,
  `items[2].cantidad`) y un mensaje en español para el usuario. No lanza excepciones.
- Aplica la misma **tolerancia de ± 1** que SUNAT al comparar importes, y cita en el código el error de SUNAT
  que previene cada regla.
- **RUC:** valida los 11 dígitos, el prefijo (10, 15, 16, 17 o 20) y el dígito verificador. No consulta si el
  RUC existe; eso lo hace SUNAT al recibir el comprobante (ERR-1083).
- **Límites que dependen de la norma** van en `ReglasValidacion`, no fijos: el monto desde el que la boleta debe
  identificar al cliente (S/ 700, duda B2) y las tasas del IGV aceptadas (18% y 10.5%, duda B1).
- La factura de venta interna exige cliente con RUC. La forma de pago solo se valida en factura.

## 2. Emisión, firma y envío

### 2.1 Flujo de emisión

```
POST /api/comprobantes
  1. Idempotencia: si la claveIdempotencia ya existe, devuelve ese comprobante.
  2. Datos de entrada: tipo (01/03), serie activa, moneda, cliente (registrado, escrito o "Clientes varios"), ítems.
  3. Cálculo (CalculadoraComprobante) con la tasa del IGV y el ICBPER de la configuración (Emision).
  4. Validación: ValidadorComprobante.Validar + ValidarCatalogosAsync. Si falla → 400 por campo.
  5. Credenciales de la empresa (ICredencialesSunat). Si faltan → 409, sin gastar número.
  6. Transacción: toma el siguiente número de la serie, genera y firma el XML, guarda el comprobante
     (estado PendienteEnvio, hash y ruta del XML) y confirma. Si algo falla, el número no se gasta.
  7. Guarda el XML firmado en el almacenamiento.
  8. Envía a SUNAT (salvo enviarAhora = false) y responde 201 con el estado final.

Worker (cada 30 s)
  Busca pendientes, errores temporales cuyo próximo intento llegó y envíos interrumpidos, y los envía uno por uno.
```

#### Numeración sin saltos ni duplicados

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

#### Envío y estados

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
responde 1033; en producción se consulta el CDR con `getStatusCdr` en vez de reenviar.

### 2.2 Firma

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

### 2.3 Servicio web

- **Direcciones** (`Sunat:UrlBeta`, `Sunat:UrlProduccion`): beta
  `https://e-beta.sunat.gob.pe/ol-ti-itcpfegem-beta/billService`; producción
  `https://e-factura.sunat.gob.pe/ol-ti-itcpfegem/billService`. Con `ModoEnvio = Ose` se usa `EmpresaCredencial.OseUrl`.
- **Sobre SOAP 1.1** armado a mano (sin WCF): cabecera WS-Security con `UsernameToken` (usuario `RUC + usuario SOL`,
  clave en texto) y los parámetros `fileName` / `contentFile` sin espacio de nombres. Cabecera HTTP
  `SOAPAction: "urn:sendBill"`.
- **ZIP:** un único XML con el mismo nombre que el ZIP (`20123456789-01-F001-1.zip` → `20123456789-01-F001-1.xml`).
  El manual del programador menciona una carpeta `dummy` dentro del ZIP; Greenter no la incluye. Se envía sin ella y se confirma en beta (F2 en `PENDIENTES.md`).
- **Fallas SOAP:** el código va en `faultcode` (`soap-env:Client.0102`) o al inicio de `faultstring`. SUNAT las
  devuelve con HTTP 500 y un sobre válido.
- Tiempo máximo de espera: `Sunat:SegundosEspera` (60 s).

### 2.4 Credenciales y archivos

| Caso | Usuario SOL | Certificado |
|---|---|---|
| La empresa registró sus credenciales en "Certificado digital" (producción, OSE **y también beta**) | `EmpresaCredencial.UsuarioSol` y la clave SOL guardada | El .pfx guardado y su contraseña |
| Beta sin credenciales registradas (respaldo para desarrollo) | `Sunat:Beta:UsuarioSol` y `Sunat:Beta:ClaveSol` (user-secrets) | El de `Sunat:Beta:Certificado` o, si no hay, uno **autofirmado por empresa** generado en memoria |

En producción u OSE, sin credenciales registradas no se envía. En beta, registra el usuario `MODDATOS`, la clave
`moddatos` y un certificado de prueba (.pfx): así se prueba el mismo camino que usarán las empresas reales.

**Dónde se guardan** (`IAlmacenSecretos`): `EmpresaCredencial` guarda solo los **nombres** de tres secretos
(`SecretoClaveSol`, `SecretoCertificado` con el .pfx en Base64 y `SecretoCertificado + "-clave"`). Por defecto los
valores van en la tabla `Secreto`, **cifrados con ASP.NET Core Data Protection** (propósito
`InvoiceSystemPE.Secretos.v1` más el nombre del secreto, así un valor copiado a otra fila no se puede leer). Las llaves
de cifrado no están en la base: carpeta local en desarrollo y, en Azure, Blob Storage protegido por una llave de Key
Vault (`ProteccionDatos`, ver `SEGURIDAD.md`); la API y el Worker deben compartirlas, y si se pierden hay que volver a
registrar las credenciales. Con `Secretos:Almacen = KeyVault` (y `KeyVault:Uri`) se usa Key Vault en su lugar. Al
reemplazar las credenciales se borran los secretos anteriores.

**Archivos** (`IAlmacenamientoArchivos`): carpeta local `Almacenamiento:RutaLocal` (por defecto
`%LOCALAPPDATA%\InvoiceSystemPE\archivos`, la misma para la API y el Worker). Rutas:
`RUC/AAAA/MM/RUC-TT-SERIE-NUMERO.xml` y `RUC/AAAA/MM/R-RUC-TT-SERIE-NUMERO.zip`. En Azure se reemplaza por Blob Storage.

### 2.5 Cómo probar contra SUNAT beta

Ni el entorno de desarrollo en la nube ni la máquina virtual pueden llegar a `e-beta.sunat.gob.pe` (lo bloquea la
lista de sitios permitidos), así que la prueba real se hace en la PC de Wilmer:

1. `dotnet run --project InvoiceSystemPE.WebAPI` y entrar a `/swagger` con un usuario que tenga una empresa.
2. `POST /api/series` con `{ "tipoDocumento": "01", "codigo": "F001" }` y con `{ "tipoDocumento": "03", "codigo": "B001" }`.
3. `POST /api/comprobantes` con el ejemplo de la sección 7. El estado esperado es `Aceptado`.
4. Repetir con una boleta sin cliente.
5. Descargar el XML y el CDR (`GET /api/comprobantes/{id}/xml` y `/cdr`) y revisar el mensaje del CDR.
6. Si SUNAT rechaza, el mensaje y el código quedan en `sunatMensaje` / `sunatCodigo`; anotarlo en `PENDIENTES.md`.
7. Opcional: emitir con `"enviarAhora": false` y arrancar `dotnet run --project InvoiceSystemPE.Worker` para ver
   que lo envía solo.

Qué confirma esta prueba: B7 (certificado autofirmado), B10 (tasa 0.00 en exonerado e inafecto), B11 (boleta sin
cliente con tipo 0 y "-"), B6 (boleta individual con `sendBill`) y el algoritmo de firma.

## 3. Notas, baja, resumen diario y PDF

### 3.1 Nota de crédito (07) y nota de débito (08)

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

### 3.2 Comunicación de baja (facturas y sus notas)

- Anula facturas (y notas asociadas a facturas) **aceptadas**, con su motivo. Identificador `RA-AAAAMMDD-n`.
- Plazo: confirmar el vigente para 2027 (B8 en PENDIENTES). Validar el plazo antes de enviar y explicarlo en claro.
- `sendSummary` devuelve un **ticket**; el resultado se consulta con `getStatus` (el Worker lo hace).
- Si SUNAT la acepta: el comprobante pasa a `Anulado`. Si la rechaza: queda como estaba y se muestra el motivo.
- Una factura con nota de crédito asociada o con estado que no lo permita no se anula: mensaje claro.

### 3.3 Resumen diario (boletas y sus notas)

Decisión tomada (B6): **las boletas se envían una por una con `sendBill`**. Por eso el resumen diario
se usa para:

1. **Anular boletas** (y notas de boletas) ya aceptadas: ítem con estado 3 del catálogo 19.
2. **(Opcional, decidir)** enviar por resumen las boletas que no se pudieron enviar con `sendBill`. Si no se hace,
   anotarlo en PENDIENTES como descartado.

- Identificador `RC-AAAAMMDD-n`; un resumen por fecha de emisión de las boletas (`FechaReferencia`).
- Reglas 2027 del resumen (gratuitas 06–09 en el catálogo 11, tasa del IGV, nombre del adquiriente):
  `CATALOGOS-SUNAT.md`.
- Revisar F12 (una boleta con fecha anterior y número mayor) contra las reglas del resumen.
- `sendSummary` + ticket + `getStatus`, como la baja. Al aceptarse, la boleta pasa a `Anulado`.

### 3.4 Tickets y CDR pendientes (Worker)

- En `SunatDispatchJob`: consultar los tickets de resúmenes y bajas en `Enviado` (`getStatus`), con espera creciente
  (`IntentosConsulta`, `ProximoIntento`). Código 98 = en proceso (volver a consultar), 0 = aceptado, 99 = con errores
  (leer el CDR). Confirmar los códigos en el manual.
- Generar y enviar automáticamente las bajas y resúmenes **solicitados** desde el panel (no hace falta que el usuario
  "arme" el lote: pide anular y el sistema agrupa por fecha).
- **F3:** si un `sendBill` devuelve 1033 (ya registrado), consultar el CDR con `getStatusCdr` (solo producción; en beta
  queda como está). Exponerlo en `IServicioSunat`.

### 3.5 PDF A4 y ticket de 80 mm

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
  sencillo; si no, queda para la configuración guiada.

## 4. Operaciones de la factura y SIRE

### 4.1 Exportación, detracción, percepción, retención y anticipos

`DatosEmision` recibe `tipoOperacion`, `tipoCambio`, `detraccion`, `percepcion`,
`retencionIgv`, `esAnticipo` y `anticipos`:

| Operación | Regla principal | XML |
|---|---|---|
| Exportación (0200/0201) | Ítems con afectación 40, cliente sin RUC ni DNI, sin IGV | Sin país PE en el cliente |
| Detracción (1001) | Bien o servicio del catálogo 54, porcentaje, cuenta del Banco de la Nación (por defecto `Empresa.CuentaDetracciones`), medio de pago del catálogo 59; monto en soles sin decimales | Leyenda 2006, `PaymentMeans` y `PaymentTerms` Detraccion |
| Percepción (2001) | Régimen 51 (2 %), 52 (1 %) o 53 (0,5 %), solo al contado, importes en soles | Leyenda 2000, cargo 51/52/53 y `PaymentTerms` Percepcion |
| Retención del IGV | Cliente agente de retención, total de más de S/ 700, solo en venta interna | Descuento 62 (3 %) |
| Anticipos | Facturas `esAnticipo` aceptadas del mismo cliente y moneda, una sola vez (`GET api/comprobantes/anticipos`) | Referencia 02, `PrepaidPayment`, descuentos 04/05/06, `PrepaidAmount` e IGV sobre la base reducida |

Atajos de emisión (solo lectura, permiso `comprobantes.emitir`): `GET api/comprobantes/ultima-venta?clienteNumeroDocumento=`
devuelve la última factura o boleta emitida al cliente con sus ítems, y `GET api/comprobantes/items-frecuentes?moneda=`
los 8 ítems más vendidos en los últimos 90 días con el precio de su última venta. No cuentan anticipos, borradores,
rechazados ni anulados.

Con tipo de cambio, la detracción, la percepción y la retención se calculan en soles. Las cuotas al crédito suman a lo más
el neto pendiente (total − detracción − retención). El PDF muestra las leyendas de cada operación. La boleta no admite
estas operaciones. Fuera de alcance: detracciones 1002–1004 (transporte de carga y pasajeros, recursos hidrobiológicos).

### 4.2 SIRE (RVIE)

`GET api/panel/ventas/exportar-sire` genera el archivo de reemplazo de la propuesta del RVIE: TXT UTF-8,
nombre `LE{RUC}{AAAAMM}00140400021{contenido}12.txt` y los campos 1 a 33 del Anexo 3 de la R.S. 112-2021/SUNAT
(aceptados y anulados; anulados en cero, notas de crédito en negativo con el comprobante que modifican). Se genera
por mes.

Guías de remisión (GRE 09 y 31): `GUIAS-REMISION.md`.