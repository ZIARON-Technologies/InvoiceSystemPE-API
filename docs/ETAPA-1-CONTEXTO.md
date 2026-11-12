# Etapa 1 — Contexto preparado (dominio y XML de factura y boleta)

> **Estado: en curso** desde el 11 nov 2026, en la rama `feature/invoice-xml`. El avance está en la sección 12. Plan general: `ziaron-foundation/13-billing/PLAN-FACTURACION.md`.

## 1. Objetivo y entregable

Generar el **XML UBL 2.1 de factura (01) y boleta (03)** a partir de los datos de una venta, con los
totales calculados como los valida SUNAT, y validarlo en local contra los XSD oficiales.
Sin firma, sin envío y sin base de datos: eso es la Etapa 2.

**Dentro:** gravado, exonerado, inafecto y gratuito; descuentos por ítem y global; ICBPER (bolsas);
PEN y USD; forma de pago contado y crédito con cuotas; monto en letras; código de producto SUNAT.

**Fuera (después del MVP):** exportación, detracción, percepción, retención, anticipos, ISC, IVAP,
guías relacionadas y los datos de sectores especiales (transporte, hospedaje, seguros, etc.).

## 2. Fuentes oficiales

Descargadas de <https://cpe.sunat.gob.pe/guias-y-manuales> el 11 nov 2026.

| Documento | Dónde está | Para qué |
|---|---|---|
| Reglas de validación, actualizado al 26.08.2026 (Excel) | `docs/sunat/fuentes/` | **Fuente principal y vigente**: campos, etiquetas, validaciones, códigos de error, catálogos, cambios |
| Extracto para factura | `docs/sunat/REGLAS-FACTURA.md` (428 validaciones) | Consultar o buscar por campo o por código |
| Extracto para boleta | `docs/sunat/REGLAS-BOLETA.md` (390 validaciones) | Igual |
| Archivos XSD 2.1 (28.02.2022) | `docs/sunat/fuentes/` (ZIP) | Validar la estructura del XML en las pruebas |
| Archivos XSL 2.1 (06.09.2022) | `docs/sunat/fuentes/` (ZIP) | Validaciones de SUNAT ejecutables en local (`ValidaExprRegFactura-2.0.1.xsl`, `ValidaExprRegBoleta-2.0.1.xsl`) |
| Guía XML Factura 2.1 y Guía XML Boleta 2.1 (PDF, v1.0 de 2017) | No están en el repo; enlace en la página de SUNAT | Ejemplos de XML. **Desactualizadas**: no traen forma de pago, ICBPER ni los cambios posteriores |

Si la guía en PDF y el Excel de reglas se contradicen, **manda el Excel**. Los XSL son de 2022: sirven
de apoyo, pero no incluyen las validaciones nuevas de 2026–2027.

## 3. Estructura del XML (orden de los elementos)

Raíz `Invoice` (la boleta también usa `Invoice`; cambia `InvoiceTypeCode` a `03`).

| # | Elemento | Contenido |
|---|---|---|
| 1 | `ext:UBLExtensions` | Contenedor donde irá la firma digital (Etapa 2) |
| 2 | `cbc:UBLVersionID` | `2.1` |
| 3 | `cbc:CustomizationID` | `2.0` |
| 4 | `cbc:ID` | `F001-123` (serie-número, el número sin ceros a la izquierda obligatorios) |
| 5 | `cbc:IssueDate`, `cbc:IssueTime` | Fecha `AAAA-MM-DD` y hora `HH:MM:SS` de Perú |
| 6 | `cbc:DueDate` | Fecha de vencimiento (opcional, solo factura) |
| 7 | `cbc:InvoiceTypeCode` | `01` o `03`; atributo `listID` = tipo de operación (catálogo 51, `0101`) |
| 8 | `cbc:Note` | Leyendas; `languageLocaleID="1000"` = monto en letras |
| 9 | `cbc:DocumentCurrencyCode` | `PEN` / `USD` |
| 10 | `cac:Signature` | Referencia a la firma (Etapa 2) |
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

## 4. Formatos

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

## 5. Cálculo (cómo lo valida SUNAT)

Casi todas las validaciones de importes aceptan una **tolerancia de ± 1** (una unidad de la moneda).
Aun así, conviene calcular exacto para que el PDF, el XML y el resumen coincidan.

### Por ítem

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

### Totales del comprobante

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

### Tasa del IGV

SUNAT acepta **18%** y **10.5%** según la fecha de emisión. La de 10.5% solo vale si el emisor está en
el padrón correspondiente (OBS-4439). El motor de cálculo debe recibir la tasa como parámetro por
empresa y fecha, no tenerla fija en 18. Esto importa para el producto de restaurantes.
Pendiente de confirmar con la norma: a quiénes aplica el 10.5% y hasta cuándo.

### Política de redondeo propuesta

1. Guardar cantidad y valor unitario con hasta 10 decimales.
2. Redondear a 2 decimales **por ítem** (valor de venta e IGV), con redondeo comercial (mitad hacia arriba).
3. Los totales son la **suma de los ítems ya redondeados**; el IGV total se recalcula sobre la base
   gravada total y debe quedar dentro de la tolerancia.
4. Como el usuario ingresa el **precio con IGV**, el valor unitario se obtiene dividiendo entre
   `1 + tasa`, y se verifica que al recomponer el precio no haya diferencias de céntimos.

## 6. Forma de pago (solo factura)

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

## 7. Cliente

| Comprobante | Regla |
|---|---|
| Factura (venta interna `0101`) | El cliente debe tener **RUC** (tipo 6), de 11 dígitos (2800, 2017). SUNAT además verifica que el RUC exista (1083) |
| Boleta | Admite cualquier tipo de documento; sin identificar: tipo `0` y número `-` (por confirmar al validar) |
| Boleta por más de S/ 700 | Debe identificar al cliente con documento y nombre. **No está en el Excel**: es regla del Reglamento de Comprobantes de Pago; hay que confirmar el monto vigente e implementarla como validación propia |

## 8. Lo que cambia el 01/01/2027 y afecta a esta etapa

- **Código de producto SUNAT:** opcional; si se envía y no es válido, rechazo (ERR-3496). Usar
  `IProductosSunat.EsValidoAsync` antes de generar el XML. Si el producto no tiene código, no se
  incluye la etiqueta `cac:CommodityClassification`.
- Lo demás (notas de crédito y débito, resumen diario) es de la Etapa 3: `docs/CATALOGOS-SUNAT.md`.

## 9. Diseño previsto (no implementado)

| Capa | Pieza | Responsabilidad |
|---|---|---|
| Domain | `CalculadoraComprobante` | Recibe ítems (cantidad, precio con IGV, afectación, descuento, bolsas), descuento global, tasa de IGV y moneda; devuelve ítems y totales calculados. Sin dependencias: se prueba sola |
| Domain | `MontoEnLetras` | "CIENTO DIECIOCHO CON 00/100 SOLES" |
| Domain | `ValidadorComprobante` | Reglas previas al envío (formatos, catálogos, cliente, forma de pago, S/ 700), con mensajes en español |
| Domain (interfaz) | `ICatalogosSunat`, `IProductosSunat` | Ya existen: consultan los catálogos en las tablas maestras |
| Sunat | `FacturaXmlBuilder` / `BoletaXmlBuilder` | Arman el XML UBL 2.1 desde el comprobante ya calculado |
| UnitTests | Pruebas del cálculo | Casos de la sección 10 |
| UnitTests | Pruebas del XML | Validación contra los XSD y comparación con XML de referencia |

Rama prevista: `feature/invoice-xml` (sale de `develop` cuando la Etapa 0 esté integrada).

## 10. Casos de prueba mínimos

1. Un ítem gravado, precio con IGV S/ 118.00 → valor 100.00, IGV 18.00, total 118.00.
2. Varios ítems gravados con precios que no dividen exacto (S/ 9.90, S/ 3.50 × 3).
3. Exonerado (20) e inafecto (30): IGV 0.
4. Mixto: gravado + exonerado + inafecto en el mismo comprobante.
5. Descuento por ítem que afecta la base (código 00).
6. Descuento global que afecta la base (código 02).
7. Ítem gratuito gravado (bonificación, 15) junto con ítems cobrados.
8. Bolsas plásticas (ICBPER).
9. Factura en dólares.
10. Factura al crédito con tres cuotas.
11. Boleta a cliente sin identificar; boleta mayor a S/ 700 sin documento (debe fallar la validación propia).
12. Tasa de IGV de 10.5%.
13. Producto con código SUNAT válido, inválido y sin código.

## 11. Por confirmar al empezar

Las dudas de norma (IGV 10.5%, boleta mayor a S/ 700, ICBPER, código de producto) están en
`docs/PENDIENTES.md`, sección B. Además:

- Monto unitario vigente del ICBPER y a quiénes aplica el IGV de 10.5% (normas, no el Excel).
- Monto vigente a partir del cual la boleta exige identificar al cliente.
- Orden exacto de los elementos según el XSD y atributos opcionales (`listAgencyName`, `schemeURI`…):
  si se envían mal, SUNAT observa; lo más simple es enviarlos con los valores exactos de las reglas.
- XML de referencia actuales (proyecto Greenter) para comparar, dado que los ejemplos de la guía son de 2017.

## 12. Avance

| Parte | Estado | Dónde |
|---|---|---|
| Cálculo de ítems y totales | **Hecho** (11 nov 2026) | `InvoiceSystemPE.Domain/Calculo/CalculadoraComprobante.cs` |
| Monto en letras | **Hecho** (11 nov 2026) | `InvoiceSystemPE.Domain/Calculo/MontoEnLetras.cs` |
| Llenado del comprobante desde el cálculo | **Hecho** (11 nov 2026) | `InvoiceSystemPE.Domain/Calculo/ComprobanteCalculado.cs` |
| Validador previo al envío (formatos, catálogos, cliente, forma de pago) | **Hecho** (11 nov 2026) | `InvoiceSystemPE.Domain/Validacion/ValidadorComprobante.cs` |
| XML UBL 2.1 de factura y boleta (sin firma) | **Hecho** (11 nov 2026) | `InvoiceSystemPE.Sunat/Ubl/FacturaBoletaXmlBuilder.cs` |
| Validación del XML contra los XSD oficiales | **Hecho** (11 nov 2026) | `InvoiceSystemPE.UnitTests/Xml` (usa el ZIP de `docs/sunat/fuentes`) |
| Contrastar el XML con SUNAT beta | Pendiente (Etapa 2) | |

### Decisiones tomadas en el cálculo

- **Lo que paga el cliente manda.** El total del ítem es `precio con IGV × cantidad` redondeado a 2 decimales; el
  valor de venta se obtiene quitándole el IGV, y el IGV es la diferencia. Así el total nunca difiere en céntimos
  del precio que vio el cliente. La diferencia con `base × tasa` es de céntimos, muy por debajo de la tolerancia
  de SUNAT (± 1); hay una prueba con 60 ítems que lo verifica.
- **La tasa del IGV y el ICBPER por bolsa son parámetros** (`ParametrosCalculo`), no constantes: dependen de la
  empresa y de la fecha (dudas B1 y B3 de `docs/PENDIENTES.md`).
- **Los descuentos se ingresan como porcentaje** (por ítem y global) y afectan la base imponible (códigos 00 y 02
  del catálogo 53). Con descuento global, el IGV se recalcula sobre la base ya descontada.
- **Operaciones gratuitas:** el precio ingresado es el valor referencial; el valor unitario va en 0, no se cobra,
  y en las gratuitas gravadas (11–16) el IGV se informa aparte (`IgvGratuito`).
- **No soportado todavía** (lanza error): IVAP (17), ISC y descuentos que no afectan la base (códigos 01 y 03).
  Exportación (40) se calcula como operación sin IGV, pero su XML queda fuera del MVP.
- **Monto en letras:** la moneda va siempre en plural ("UNO CON 00/100 SOLES"), como es habitual en los
  comprobantes peruanos.

### Decisiones tomadas en el XML

- El generador recibe las entidades `Comprobante` (con sus ítems y cuotas) y `Empresa` ya calculadas; no consulta la
  base de datos. Una misma clase sirve para factura y boleta: ambas usan la raíz `Invoice`.
- El XML sale **sin firma**. `ext:UBLExtensions/ext:UBLExtension/ext:ExtensionContent` queda vacío para la firma
  (Etapa 2), y `cac:Signature` ya referencia el identificador `SignatureSP`.
- La **forma de pago** solo va en factura. En crédito, el monto pendiente es la suma de las cuotas.
- En una **operación gratuita**, `ComprobanteItem.PrecioUnitario` guarda el valor referencial y `ValorUnitario`
  queda en 0. El IGV de las gratuitas gravadas va en su subtotal (tributo 9996), pero no suma al total de tributos.
- El **código de producto SUNAT** solo se incluye si el ítem lo tiene.
- No se envían los atributos opcionales (`listAgencyName`, `schemeURI`, etc.): si van mal SUNAT observa, y sin
  ellos no hay nada que observar.
- Que el XML cumpla el XSD **no garantiza** que SUNAT lo acepte: el XSD revisa la estructura, no las reglas de
  negocio. La confirmación real es el envío a beta (Etapa 2).

### Decisiones tomadas en el validador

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
- No valida todavía los plazos de envío ni que la fecha de emisión no sea futura: se verá en la Etapa 2.