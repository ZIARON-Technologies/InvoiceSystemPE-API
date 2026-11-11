# Reglas de validación SUNAT — Factura electrónica (UBL 2.1)

> Generado de la hoja `Factura2_0` de **Reglas de validación - actualizado al 26.08.2026** (`docs/sunat/fuentes/`). No editar a mano. Solo incluye los campos del alcance del MVP; para sectores especiales (transporte, detracción, percepción, anticipos, exportación…) ver el Excel.

Cada campo indica: condición (**M** obligatorio, **C** condicional), tipo y longitud, y la etiqueta UBL. Debajo, las validaciones: si se cumple la condición descrita, SUNAT devuelve ese código (**ERROR** rechaza el comprobante; **OBSERV** lo acepta con observación).


## 1. Versión del UBL

- Nivel: Global · Condición: **M** · Tipo: `an3` · Formato/valor: "2.1"
- Etiqueta: `/Invoice/cbc:UBLVersionID`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2075 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe informacion de UBLVersionID |
|  | ERROR | 2074 | El valor del Tag UBL es diferente de "2.1" | UBLVersionID - La versión del UBL no es correcta |

## 2. Versión de la estructura del documento

- Nivel: Global · Condición: **M** · Tipo: `an3` · Formato/valor: "2.0"
- Etiqueta: `/Invoice/cbc:CustomizationID`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2073 | No existe el Tag UBL o es vacío | El XML no existe informacion de CustomizationID |
|  | ERROR | 2072 | El valor del Tag UBL es diferente de "2.0" | CustomizationID - La versión del documento no es la correcta |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |

## 3. Numeración, conformada por serie y número correlativo

- Nivel: Global · Condición: **M** · Tipo: `an..13` · Formato/valor: <Serie>-<Número>
- Etiqueta: `/Invoice/cbc:ID`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 1035 | El número de serie del Tag UBL es diferente al número de serie del archivo | Numero de Serie del nombre del archivo no coincide con el consignado en el contenido del archivo XML |
|  | ERROR | 1036 | El número de comprobante del Tag UBL es diferente al número de comprobante del archivo | Número de documento en el nombre del archivo no coincide con el consignado en el contenido del XML |
|  | ERROR | 1001 | El formato del Tag UBL no tiene el formato: - [F][A-Z0-9]{3}-[0-9]{1,8} - [0-9]{1,4}-[0-9]{1,8} | ID - El dato SERIE-CORRELATIVO no cumple con el formato de acuerdo al tipo de comprobante |
|  | ERROR | 1033 | Si la serie NO empieza con número, y el valor del Tag UBL se encuentra en el listado con indicador de estado igual a 1 | El comprobante fue registrado previamente con otros datos |
|  | ERROR | 1032 | Si la serie empieza con número, y el valor del Tag UBL se encuentra en el listado con indicador de estado igual a 2 Si la serie NO empieza con número, y el valor del Tag UBL se encuentra en el listado con indicador de estado igual a 0 o 2 | El comprobante ya esta informado y se encuentra con estado anulado o rechazado |
|  | OBSERV | 4204 | Si la serie empieza con número, el Tag UBL no se encuentra en el listado | Comprobante físico no se encuentra autorizado como comprobante de contingencia |
|  | ERROR | 3207 | Si la serie empieza con número, el Tag UBL no se encuentra en el listado | Comprobante físico no se encuentra autorizado |

## 4. Fecha de emisión

- Nivel: Global · Condición: **M** · Tipo: `an10` · Formato/valor: YYYY-MM-DD
- Etiqueta: `/Invoice/cbc:IssueDate`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2108 | Si serie del documento no inicia con número: La diferencia entre la fecha de recepción del XML y el valor del Tag UBL es mayor al plazo máximo vigente. | Presentacion fuera de fecha |
|  | ERROR | 2329 | El valor del Tag UBL es mayor a dos días de la fecha de envío del comprobante | La fecha de emision se encuentra fuera del limite permitido |

## 5. Hora de emisión

- Nivel: Global · Condición: **C** · Tipo: `an8` · Formato/valor: hh:mm:ss
- Etiqueta: `/Invoice/cbc:IssueTime`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|

## 6. Tipo de documento

- Nivel: Global · Condición: **M** · Tipo: `an2` · Formato/valor: (Catálogo N.° 01)
- Etiqueta: `/Invoice/cbc:InvoiceTypeCode`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 1004 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe informacion de InvoiceTypeCode |
|  | ERROR | 1003 | El valor del Tag UBL es diferente al tipo de documento del archivo | InvoiceTypeCode - El valor del tipo de documento es invalido o no coincide con el nombre del archivo |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Tipo de Documento' | El dato ingresado como atributo @listName es incorrecto. |
| `@listURI` | OBSERV | 4253 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo01' | El dato ingresado como atributo @listURI es incorrecto. |

## 7. Tipo de moneda en la cual se emite la factura electrónica

- Nivel: Global · Condición: **M** · Tipo: `an3` · Formato/valor: (Catálogo N.° 02)
- Etiqueta: `/Invoice/cbc:DocumentCurrencyCode`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2070 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe informacion de DocumentCurrencyCode |
|  | ERROR | 3088 | El valor del Tag UBL es diferente al listado. | El valor ingresado como moneda del comprobante no es valido (catalogo nro 02). |
|  | ERROR | 2071 | La moneda de los totales de línea y totales de comprobantes (excepto para los totales de Percepción y Detracción) es diferente al valor del Tag UBL | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `@listID` | OBSERV | 4254 | Si existe el atributo, el valor ingresado es diferente a 'ISO 4217 Alpha' | El dato ingresado como atributo @listID es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Currency' | El dato ingresado como atributo @listName es incorrecto. |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'United Nations Economic Commission for Europe' | El dato ingresado como atributo @listAgencyName es incorrecto. |

## 8. Fecha de vencimiento

- Nivel: Global · Condición: **C** · Tipo: `an10` · Formato/valor: YYYY-MM-DD
- Etiqueta: `/Invoice/cbc:DueDate`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|

## 9. Firma digital

- Nivel: Global · Condición: **M** · Tipo: `an..3000`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|

## 10. Número de RUC

- Nivel: Global · Condición: **M** · Tipo: `n11`
- Etiqueta: `/Invoice/cac:AccountingSupplierParty/cac:Party/cac:PartyIdentification/cbc:ID (Número de RUC)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3089 | Existe más de un Tag UBL cac:AccountingSupplierParty/cac:Party/cac:PartyIdentification | El XML contiene mas de un tag como elemento de numero de documento del emisor |
|  | ERROR | 1034 | El valor del Tag UBL es diferente al RUC del nombre del XML | Número de RUC del nombre del archivo no coincide con el consignado en el contenido del archivo XML |
|  | ERROR | 2010 | El valor del Tag UBL tiene un ind_estado diferente "00" en el listado | El contribuyente no esta activo |
|  | ERROR | 2011 | El valor del Tag UBL tiene un ind_condicion igual a "12" en el listado | El contribuyente no esta habido |
|  | ERROR | 3097 | Si 'Tipo de operación' es '0201 Exportación de Servicios – Prestación servicios realizados íntegramente en el país', no existe ind_padron igual a "05" en el listado para el valor del Tag UBL | El emisor a la fecha no se encuentra registrado ó habilitado en el Registro de exportadores de servicios SUNAT |
|  | ERROR | 1078 | El valor del Tag UBL se encuentra en el padrón de obligados a emitir a través de SEE-OSE Validación no aplica para SEE-OSE | El emisor no se encuentra autorizado a emitir en el SEE-Desde los sistemas del contribuyente |
|  | ERROR | 3281 | Si 'Tipo de operación' es '2106 Venta nacional a turistas - Tax Free', no existe ind_padron igual a "14" en el listado para el valor del Tag UBL | El emisor electrónico no se encuentra inscrito en el Registro de Establecimientos Autorizados (REA) |
|  | ERROR | 1086 | El valor del Tag UBL se encuentra en el listado de Sujetos sin capacidad operativa (ind_padron igual a "02") y "Fecha de emisión" del comprobante comprendida en el rango de vigencia | El emisor electronico es un Sujeto sin capacidad operativa (SSCO) |
| `cac:AccountingSupplierParty/cac:Party/cac:PartyIdentification/cbc:ID@schemeID (Tipo de documento de identidad)` | ERROR | 1008 | No existe el atributo o es vacío | El XML no contiene el tag o no existe informacion en tipo de documento del emisor. |
|  | ERROR | 1007 | El valor del Tag UBL es diferente a "6" | El dato ingresado no cumple con el estandar |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Documento de Identidad' | El dato ingresado como atributo @schemeName es incorrecto. |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeURI` | OBSERV | 4257 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo06' | El dato ingresado como atributo @schemeURI es incorrecto. |

## 11. Nombre comercial

- Nivel: Global · Condición: **C** · Tipo: `an..1500`
- Etiqueta: `/Invoice/cac:AccountingSupplierParty/cac:Party/cac:PartyName/cbc:Name`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | OBSERV | 4092 | Si existe el tag, el formato del Tag UBL es diferente a alfanumérico de hasta 1500 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | El nombre comercial del emisor no cumple con el formato establecido |

## 12. Apellidos y nombres, denominación o razón social

- Nivel: Global · Condición: **M** · Tipo: `an..1500`
- Etiqueta: `/Invoice/cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cbc:RegistrationName`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 1037 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe informacion de RegistrationName del emisor del documento |
|  | OBSERV | 4338 | El formato del Tag UBL es diferente a alfanumérico de hasta 1500 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | RegistrationName - El nombre o razon social del emisor no cumple con el estandar |

## 13. Domicilio fiscal

- Nivel: Global · Condición: **C** · Tipo: `an..200`
- Etiqueta: `/Invoice/cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cac:RegistrationAddress/cac:AddressLine/cbc:Line (Dirección completa y detallada)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | OBSERV | 4094 | Si existe el tag, El formato del Tag UBL es diferente a alfanumérico de 3 a 200 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | La dirección completa y detallada del domicilio fiscal del emisor no cumple con el formato establecido |
| `cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cac:RegistrationAddress/cbc:CitySubdivisionName (Urbanización)` | OBSERV | 4095 | Si existe el tag, El formato del Tag UBL es diferente a alfanumérico de 1 a 25 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | La urbanización del domicilio fiscal del emisor no cumple con el formato establecido |
| `cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cac:RegistrationAddress/cbc:CityName (Provincia)` | OBSERV | 4096 | Si existe el tag, el formato del Tag UBL es diferente a alfanumérico de 1 a 30 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | La provincia del domicilio fiscal del emisor no cumple con el formato establecido |
| `cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cac:RegistrationAddress/cbc:ID (Código de ubigeo)` | OBSERV | 4093 | Si el Tag UBL existe, el valor del Tag UBL no está en el listado | El codigo de ubigeo del domicilio fiscal del emisor no es válido |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:INEI' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Ubigeos' | El dato ingresado como atributo @schemeName es incorrecto. |
| `cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cac:RegistrationAddress/cbc:CountrySubentity (Departamento)` | OBSERV | 4097 | Si existe el tag, El formato del Tag UBL es diferente a alfanumérico de 1 a 30 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | El departamento del domicilio fiscal del emisor no cumple con el formato establecido |
| `cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cac:RegistrationAddress/cbc:District (Distrito)` | OBSERV | 4098 | Si existe el tag, El formato del Tag UBL es diferente a alfanumérico de 1 a 30 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | El distrito del domicilio fiscal del emisor no cumple con el formato establecido |
| `cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cac:RegistrationAddress/cac:Country/cbc:IdentificationCode (Código de país)` | OBSERV | 4041 | Si el Tag UBL existe, el valor del Tag UBL es diferente a PE | El codigo de pais debe ser PE |
| `@listID` | OBSERV | 4254 | Si existe el atributo, el valor ingresado es diferente a 'ISO 3166-1' | El dato ingresado como atributo @listID es incorrecto. |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'United Nations Economic Commission for Europe' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Country' | El dato ingresado como atributo @listName es incorrecto. |

## 14. Dirección del lugar en el que se entrega el bien. Dato exclusivo para ventas itinerantes. - Dirección completa y detallada - Urbanización - Provincia - Código de ubigeo - Departamento - Distrito - Código de país

- Nivel: Global · Condición: **C** · Tipo: `an..200`
- Etiqueta: `/Invoice/cac:Delivery/cac:DeliveryLocation/cac:Address/cac:AddressLine/cbc:Line (Dirección completa y detallada)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | OBSERV | 4236 | Si existe el tag, el formato del Tag UBL es diferente a alfanumérico de 3 a 200 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | El dato ingresado como direccion completa y detallada no cumple con el formato establecido. |
| `cac:Delivery/cac:DeliveryLocation/cac:Address/cbc:CitySubdivisionName (Urbanización)` | OBSERV | 4238 | Si existe el tag, el formato del Tag UBL es diferente a alfanumérico de 1 a 25 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | El dato ingresado como urbanización no cumple con el formato establecido |
| `cac:Delivery/cac:DeliveryLocation/cac:Address/cbc:CityName (Provincia)` | OBSERV | 4239 | Si existe el tag, el formato del Tag UBL es diferente a alfanumérico de 1 a 30 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | El dato ingresado como provincia no cumple con el formato establecido |
| `cac:Delivery/cac:DeliveryLocation/cac:Address/cbc:ID (Código de ubigeo)` | OBSERV | 4231 | Si el Tag UBL existe, el valor del Tag UBL no está en el listado | El código de Ubigeo no existe en el listado. |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:INEI' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Ubigeos' | El dato ingresado como atributo @schemeName es incorrecto. |
| `cac:Delivery/cac:DeliveryLocation/cac:Address/cbc:CountrySubentity (Departamento)` | OBSERV | 4240 | Si existe el tag, el formato del Tag UBL es diferente a alfanumérico de 1 a 30 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | El dato ingresado como departamento no cumple con el formato establecido |
| `cac:Delivery/cac:DeliveryLocation/cac:Address/cbc:District (Distrito)` | OBSERV | 4241 | Si existe el tag, el formato del Tag UBL es diferente a alfanumérico de 1 a 30 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | El dato ingresado como distrito no cumple con el formato establecido |
| `cac:Delivery/cac:DeliveryLocation/cac:Address/cac:Country/cbc:IdentificationCode (Código de país)` | OBSERV | 4041 | Si el Tag UBL existe y 'Tipo de operación' es diferente de '0201' y '0208', el valor del Tag UBL es diferente a 'PE' | El codigo de pais debe ser PE |
| `@listID` | OBSERV | 4254 | Si existe el atributo, el valor ingresado es diferente a 'ISO 3166-1' | El dato ingresado como atributo @listID es incorrecto. |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'United Nations Economic Commission for Europe' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Country' | El dato ingresado como atributo @listName es incorrecto. |

## 15. Código del pais del uso, explotación o aprovechamiento del servicio

- Nivel: Global · Condición: **C** · Tipo: `an2` · Formato/valor: (Catálogo N.° 04)
- Etiqueta: `/Invoice/cac:Delivery/cac:DeliveryLocation/cac:Address/cac:Country/cbc:IdentificationCode (Código de país)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3098 | Si 'Tipo de operación' es '0201' o '0208', si el Tag UBL no existe o es vacio. | El XML no contiene el tag o no existe información del pais de uso, exploración o aprovechamiento |
|  | ERROR | 3099 | Si 'Tipo de operación' es '0201' o '0208' y el Tag UBL existe, el valor es diferente al Catálogo 04 o el valor es igual a 'PE' | El dato ingresado como pais de uso, exploracion o aprovechamiento es incorrecto. |
| `@listID` | OBSERV | 4254 | Si existe el atributo, el valor ingresado es diferente a 'ISO 3166-1' | El dato ingresado como atributo @listID es incorrecto. |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'United Nations Economic Commission for Europe' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Country' | El dato ingresado como atributo @listName es incorrecto. |

## 16. Código asignado por la SUNAT para el establecimiento anexo declarado en el RUC. De informar un código distinto a 0000, se verificará que corresponda al código del establecimiento anexo que SUNAT tiene registrado en sus sistemas. El citado código puede ser revisado en la opción consulta de RUC de SUNAT Virtual.

- Nivel: Global · Condición: **M** · Tipo: `an4` · Formato/valor: n4
- Etiqueta: `/Invoice/cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cac:RegistrationAddress/cbc:AddressTypeCode`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3030 | Si Serie del documento no inicia con número, no existe el Tag UBL o es vacío | El XML no contiene el tag o no existe información del código de local anexo del emisor |
|  | OBSERV | 4198 | Si Serie del documento inicia con número, no existe el Tag UBL o es vacío | El XML no contiene el tag o no existe información del código de local anexo del emisor |
|  | ERROR | 3239 | Si Serie del documento no inicia con número y el Tag UBL es diferente de '0000', el valor del Tag UBL no está en el listado | El código de local anexo consignado no se encuentra declarado en el RUC |
|  | OBSERV | 4199 | Si el Tag UBL existe y es diferente de vacío y es diferente de '0000' y Serie del documento inicia con número, el valor del Tag UBL no está en el listado | El código de local anexo consignado no se encuentra declarado en el RUC |
|  | OBSERV | 4242 | Si el Tag UBL existe y es diferente de vacío, el valor del Tag es diferente a numérico de 4 dígitos. | El dato ingresado como local anexo no cumple con el formato establecido |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Establecimientos anexos' | El dato ingresado como atributo @listName es incorrecto. |

## 17. Tipo y número de documento del adquirente o usuario

- Nivel: Global · Condición: **M** · Tipo: `an..15`
- Etiqueta: `/Invoice/cac:AccountingCustomerParty/cac:Party/cac:PartyIdentification/cbc:ID (Número de documento)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3090 | Existe más de un Tag UBL en el XML cac:AccountingCustomerParty/cac:Party/cac:PartyIdentification | El XML contiene mas de un tag como elemento de numero de documento del receptor. |
|  | ERROR | 2014 | No existe el Tag UBL | El XML no contiene el tag o no existe informacion del número de documento de identidad del receptor del documento |
|  | ERROR | 2017 | Si 'Tipo de documento del adquiriente o usuario' es '6', el formato del Tag UBL es diferente a numérico de 11 dígitos | El numero de documento de identidad del receptor debe ser RUC |
|  | ERROR | 1083 | Si 'Tipo de documento del adquiriente o usuario' es '6', el valor del Tag UBL no está en el listado | El numero de RUC del receptor no existe |
|  | OBSERV | 4013 | Si 'Tipo de documento del adquiriente o usuario' es '6', el valor del Tag UBL tiene un ind_estado diferente a 00 en el listado | El RUC del receptor no esta activo |
|  | OBSERV | 4014 | Si 'Tipo de documento del adquiriente o usuario' es '6', el valor del Tag UBL tiene un ind_condicion igual a '12' en el listado | El RUC del receptor no esta habido |
|  | ERROR | 2802 | Si 'Tipo de documento del adquiriente o usuario' es '4' o '7' o '0' o 'A' o 'B' o 'C' o 'D' o 'E' o 'G', el formato del Tag UBL es diferente a alfanumérico de hasta 15 caracteres (se considera cualquier carácter, no permite 'whitespace character': espacio, salto de línea, fin de línea, tab, etc.) | El dato ingresado como numero de documento de identidad del receptor no cumple con el formato establecido |
|  | ERROR | 2801 | Si el 'Tipo de documento de identidad del adquiriente o usuario' es '1', el formato del Tag UBL es diferente de numérico de 8 dígitos | El DNI ingresado no cumple con el estandar. |
| `cac:AccountingCustomerParty/cac:Party/cac:PartyIdentification/cbc:ID@schemeID (Tipo de documento de identidad)` | ERROR | 2015 | No existe el atributo | El XML no contiene el tag o no existe informacion del tipo de documento de identidad del receptor del documento |
|  | ERROR | 2800 | Si 'Tipo de operación' es '0200' o '0201' o '0204', y no existe Leyenda con 'Código de leyenda' igual a '2008', el valor del Tag UBL es '6' | El dato ingresado en el tipo de documento de identidad del receptor no esta permitido. |
|  | ERROR | 2800 | Si 'Tipo de operación' es '0200' o '0201' o '0202' o '0203' '0204' o '0205' '0206' o '0207' '0208' o '0401', y el valor del Tag UBL es diferente al listado y guion '-' | El dato ingresado en el tipo de documento de identidad del receptor no esta permitido. |
|  | ERROR | 2800 | Si 'Tipo de operación' es '0112 Venta Interna - Sustenta Gastos Deducibles Persona Natural', el valor del Tag UBL es diferente de '1' y '6' | El dato ingresado en el tipo de documento de identidad del receptor no esta permitido. |
|  | ERROR | 2800 | Si 'Tipo de operación' es '2106 Venta nacional a turistas - Tax Free', el valor del Tag UBL es diferente de '7', 'B' y 'G'. | El dato ingresado en el tipo de documento de identidad del receptor no esta permitido. |
|  | ERROR | 2800 | Si no es uno de los cuatro casos anteriores, el valor del Tag UBL es diferente de '6' | El dato ingresado en el tipo de documento de identidad del receptor no esta permitido. |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Documento de Identidad' | El dato ingresado como atributo @schemeName es incorrecto. |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeURI` | OBSERV | 4257 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo06' | El dato ingresado como atributo @schemeURI es incorrecto. |

## 18. Apellidos y nombres, denominación o razón social del adquirente o usuario

- Nivel: Global · Condición: **M** · Tipo: `an..1500`
- Etiqueta: `/Invoice/cac:AccountingCustomerParty/cac:Party/cac:PartyLegalEntity/cbc:RegistrationName`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2021 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe informacion de RegistrationName del receptor del documento |
|  | ERROR | 2022 | El formato del Tag UBL es diferente a alfanumérico de 3 hasta 1500 caracteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | RegistrationName - El dato ingresado no cumple con el estandar |

## 19. Dirección del adquiriente o usuario

- Nivel: Global · Condición: **C** · Tipo: `an..200`
- Etiqueta: `/Invoice/cac:AccountingCustomerParty/cac:Party/cac:PartyLegalEntity/cac:RegistrationAddress/cac:AddressLine/cbc:Line (Dirección completa y detallada)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|

## 20. Tipo y número de documento de identidad de otros participantes asociados a la transacción Apellidos y nombres, denominación o razón social de otros participantes asociados a la transacción

- Nivel: Global · Condición: **C** · Tipo: `an..15`
- Etiqueta: `/Invoice/cac:AccountingCustomerParty/cac:Party/cac:PartyLegalEntity/cac:ShareholderParty/cac:Party/cac:PartyIdentification/cbc:ID (Número de documento)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|

## 21. Tipo y número de documento de identidad del sujeto que realiza la operación por cuenta del adquirente o usuario

- Nivel: Global · Condición: **C** · Tipo: `an..15`
- Etiqueta: `/Invoice/cac:BuyerCustomerParty/cac:Party/cac:PartyIdentification/cbc:ID (Número de documento)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|

## 22. Tipo y numeración de la guía de remisión relacionada con la operación

- Nivel: Global · Condición: **C** · Tipo: `an..30`
- Etiqueta: `/Invoice/cac:DespatchDocumentReference/cbc:ID (Número de documento)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | OBSERV | 4006 | Si el Tag UBL existe, el formato del Tag UBL es diferente a: - [T][A-Z0-9]{3}-[0-9]{1,8} - [0-9]{4}-[0-9]{1,8} - [EG0][1-4]{1}-[0-9]{1,8} - [EG07] {4}-[0-9]{1,8} - [G][0-9]{3}-[0-9]{1,8} - [V][A-Z0-9]{3}-[0-9]{1,8} | El ID de las guias debe tener informacion de la SERIE-NUMERO de guia. |
|  | ERROR | 2364 | El "Tipo de la guía de remisión relacionada" concatenada con el valor del Tag UBL se repite en el /Invoice | El comprobante contiene un tipo y número de Guía de Remisión repetido |
| `cac:DespatchDocumentReference/cbc:DocumentTypeCode (Tipo de guía relacionada)` | OBSERV | 4005 | Si existe el "Número de la guía de remisión relacionada", el formato del Tag UBL es diferente de '09' y '31' | El DocumentTypeCode de las guias debe ser 09 o 31 |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Tipo de Documento' | El dato ingresado como atributo @listName es incorrecto. |
| `@listURI` | OBSERV | 4253 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo01' | El dato ingresado como atributo @listURI es incorrecto. |

## 23. Tipo y número de otro documento relacionado con la operación

- Nivel: Global · Condición: **C** · Tipo: `an..30`
- Etiqueta: `/Invoice/cac:AdditionalDocumentReference/cbc:ID (Número de documento)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | OBSERV | 4010 | Si el Tag UBL existe, el formato del Tag UBL es diferente a alfanumérico de hasta 30 caracteres (se considera cualquier carácter, no permite "whitespace character": espacio, salto de línea, fin de línea, tab, etc.) | El ID de los documentos relacionados no cumplen con el estandar. |
|  | ERROR | 2365 | El "Tipo de otro documento relacionado" concatenada con el valor del Tag UBL se repite en el /Invoice | El comprobante contiene un tipo y número de Documento Relacionado repetido |
| `cac:AdditionalDocumentReference/cbc:DocumentTypeCode (Tipo de documento relacionado)` | OBSERV | 4009 | Si existe el "Número de otro documento relacionado", el formato del Tag UBL es diferente de '02', '03', '04', '05', '06', '07', '08', '09', '99' | El DocumentTypeCode de Otros documentos relacionados tiene valores incorrectos. |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Tipo de Documento' | El dato ingresado como atributo @listName es incorrecto. |
| `@listURI` | OBSERV | 4253 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo12' | El dato ingresado como atributo @listURI es incorrecto. |

## 24. Número de orden del Ítem

- Nivel: Ítem · Condición: **M** · Tipo: `n..3`
- Etiqueta: `/Invoice/cac:InvoiceLine/cbc:ID`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2023 | El formato del Tag UBL es diferente de numérico de hasta 3 dígitos; o, es igual cero. | El Numero de orden del item no cumple con el formato establecido |
|  | ERROR | 2752 | Existe otro cac:InvoiceLine con el mismo valor del Tag UBL (cbc:ID) | El número de ítem no puede estar duplicado. |

## 25. Unidad de medida por ítem

- Nivel: Ítem · Condición: **M** · Tipo: `an..3` · Formato/valor: (Catálogo N.° 03)
- Etiqueta: `/Invoice/cac:InvoiceLine/cbc:InvoicedQuantity@unitCode`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2883 | No existe el atributo del Tag UBL o es vacío | Es obligatorio indicar la unidad de medida del ítem |
|  | ERROR | 2936 | Si existe el atributo, el valor es diferente al Catálogo N.° 03 | El dato ingresado como unidad de medida no corresponde al valor esperado |
| `@unitCodeListID` | OBSERV | 4258 | Si existe el atributo, el valor ingresado es diferente a 'UN/ECE rec 20' | El dato ingresado como atributo @unitCodeListID es incorrecto. |
| `@unitCodeListAgencyName` | OBSERV | 4259 | Si existe el atributo, el valor ingresado es diferente a 'United Nations Economic Commission for Europe' | El dato ingresado como atributo @unitCodeListAgencyName es incorrecto. |

## 26. Cantidad de unidades por ítem

- Nivel: Ítem · Condición: **M** · Tipo: `an..23` · Formato/valor: n(12,10)
- Etiqueta: `/Invoice/cac:InvoiceLine/cbc:InvoicedQuantity`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2024 | No existe el Tag UBL o es cero (0) | El XML no contiene el tag InvoicedQuantity en el detalle de los Items o es cero (0) |
|  | ERROR | 2025 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 10 decimales | InvoicedQuantity El dato ingresado no cumple con el estandar |

## 27. Código de producto

- Nivel: Ítem · Condición: **C** · Tipo: `an..30`
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:Item/cac:SellersItemIdentification/cbc:ID`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | OBSERV | 4269 | Si el tag existe, el formato del Tag UBL es diferente de alfanumérico de 1 a 30 carácteres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | El dato ingresado como codigo de producto no cumple con el formato establecido. |

## 28. Codigo de producto SUNAT

- Nivel: Ítem · Condición: **C** · Tipo: `n..8` · Formato/valor: (Catálogo N.° 25, 25.1, 25.2 y 25.3)
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:Item/cac:CommodityClassification/cbc:ItemClassificationCode`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | OBSERV | 4331 | Si 'Número de RUC' del emisor es obligado a enviar Código de producto (se encuentra en el listado con ind_padron = '12'), y no existe el Tag UBL y no existe el 'Código de producto GTIN' | Debe consignar obligatoriamente Codigo de producto SUNAT o Codigo de producto GTIN |
|  | OBSERV ERROR | 3496 | Si el tag existe, el formato del Tag UBL es diferente a numérico de 8 dígitos | El Código producto de SUNAT no es válido |
|  | OBSERV ERROR | 3496 | Si el tag existe, el valor del Tag UBL es diferente de 8 ceros ('00000000') y diferente de 8 nueves ('99999999'), y no se encuentra en el listado | El Código producto de SUNAT no es válido |
|  | OBSERV | 4332 | Si el tag existe, si el valor del Tag UBL no se encuentra en el listado | El Código producto de SUNAT no es válido |
|  | OBSERV | 4337 | Si el tag existe y tiene una longitud de 8 posiciones, el valor del Tag UBL termina en 6 ceros ('000000') o termina en 4 ceros ('0000') | El Codigo de producto SUNAT debe especificarse como minimo al tercer nivel jerarquico (a nivel de clase del codigo UNSPSC) |
|  | ERROR | 3181 | Si 'Tipo de operación' es '0112 Venta Interna - Sustenta Gastos Deducibles Persona Natural', el comprobante no contiene ninguna línea con 'Código de producto SUNAT' con valor '84121901' o '80131501' | El dato ingresado como Codigo de producto SUNAT no corresponde al valor esperado para tipo de operación. |
| `@listID` | OBSERV | 4254 | Si existe el atributo, el valor ingresado es diferente a 'UNSPSC' | El dato ingresado como atributo @listID es incorrecto. |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'GS1 US' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Item Classification' | El dato ingresado como atributo @listName es incorrecto. |

## 29. Código de producto GTIN

- Nivel: Ítem · Condición: **C** · Tipo: `an..14`
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:Item/cac:StandardItemIdentification/cbc:ID (Código de producto GTIN)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | OBSERV | 4334 | Si el atributo @schemeID del tag es GTIN-8, y la longitud del Tag UBL es diferente de 8 caracteres | El código de producto GS1 no cumple el estandar |
|  | OBSERV | 4334 | Si el atributo @schemeID del tag es GTIN-12, y la longitud del Tag UBL es diferente de 12 caracteres | El código de producto GS1 no cumple el estandar |
|  | OBSERV | 4334 | Si el atributo @schemeID del tag es GTIN-13, y la longitud del Tag UBL es diferente de 13 caracteres | El código de producto GS1 no cumple el estandar |
|  | OBSERV | 4334 | Si el atributo @schemeID del tag es GTIN-14, y la longitud del Tag UBL es diferente de 14 caracteres | El código de producto GS1 no cumple el estandar |
|  | OBSERV | 4333 | Si el tag existe y no existe el atributo @schemeID (Tipo de estructura GTIN) | Si utiliza el estandar GS1 debe especificar el tipo de estructura GTIN |
| `@schemeID (Tipo de estructura GTIN)` | OBSERV | 4335 | Si existe el atributo, el valor ingresado es diferente a 'GTIN-8', 'GTIN-12', 'GTIN-13' y 'GTIN-14' | El tipo de estructura GS1 no tiene un valor permitido |

## 30. Número de placa del vehículo automotor

- Nivel: Ítem · Condición: **C** · Tipo: `an..100` · Formato/valor: (Catálogo N.° 55)
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:Item/cac:AdditionalItemProperty/cbc:Name`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | OBSERV | 4235 | Si existe el tag y es vacío | No existe información en el nombre del concepto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Propiedad del item' | El dato ingresado como atributo @listName es incorrecto. |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listURI` | OBSERV | 4253 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo55' | El dato ingresado como atributo @listURI es incorrecto. |
| `cac:InvoiceLine/cac:Item/cac:AdditionalItemProperty/cbc:Value` | ERROR | 3064 | De existir 'Código del concepto' igual a '7000' y no existe el tag. | El XML no contiene tag o no existe información del valor del concepto por linea. |

## 31. Descripción detallada del servicio prestado, bien vendido o cedido en uso, indicando las características

- Nivel: Ítem · Condición: **M** · Tipo: `an..500`
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:Item/cbc:Description`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2026 | No existe el Tag UBL o es vacío | El XML no contiene el tag cac:Item/cbc:Description en el detalle de los Items |
|  | ERROR | 2027 | El formato del Tag UBL es diferente a alfanumérico de 1 hasta 500 caracteres (se considera cualquier carácter, permite "whitespace character": espacio, salto de línea, fin de línea, tab, etc.) | El XML no contiene el tag o no existe informacion de cac:Item/cbc:Description del item |

## 32. Valor unitario por ítem

- Nivel: Ítem · Condición: **M** · Tipo: `an..23` · Formato/valor: n(12,10)
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:Price/cbc:PriceAmount`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2068 | No existe el Tag UBL | El XML no contiene el tag cac:Price/cbc:PriceAmount en el detalle de los Items |
|  | ERROR | 2369 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 10 decimales y diferente de cero. Nota: En casos de enteros, el valor monetario no debe tener ceros a la izquierda. | El dato ingresado en PriceAmount del Valor de venta unitario por item no cumple con el formato establecido |
|  | ERROR | 2640 | Si existe en la línea un cac:TaxSubtotal con 'Código de tributo por línea' igual a '9996' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), el valor del Tag UBL es mayor a 0 (cero) | Operacion gratuita, solo debe consignar un monto referencial |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor del atributo es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 33. Precio de venta unitario por item

- Nivel: Ítem · Condición: **M** · Tipo: `an..23` · Formato/valor: n(12,10)
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:PricingReference/cac:AlternativeConditionPrice/cbc:PriceAmount (Valor)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2028 | No existe el Tag UBL | Debe existir el tag cac:AlternativeConditionPrice |
|  | ERROR | 2367 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 10 decimales y diferente de cero | El dato ingresado en PriceAmount del Precio de venta unitario por item no cumple con el formato establecido |
|  | ERROR | 3270 | Si no existe en la misma línea un cac:TaxSubtotal con 'Código de tributo por línea' igual a '9996' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), y el valor del Tag UBL es diferente al resultado de dividir: la sumatoria del 'Valor de venta por ítem' más el 'Monto total de tributos del ítem' menos los 'Monto de descuentos' que no afectan la base imponible del ítem ('Código de motivo de descuento' igual a '01') más los 'Monto de cargos' que no afectan la base imponible del ítem ('Código de motivo de cargo' igual a '48'), entre la 'Cantidad de unidades por ítem' (con una tolerancia + -1) | El precio unitario de la operación que está informando difiere de los cálculos realizados en base a la información remitida |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor del atributo es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:InvoiceLine/cac:PricingReference/cac:AlternativeConditionPrice/cbc:PriceTypeCode (Código de precio)` | ERROR | 2410 | El valor del Tag UBL es diferente al listado | Se ha consignado un valor invalido en el campo cbc:PriceTypeCode |
|  | ERROR | 2409 | Existe en el mismo ítem otro cac:AlternativeConditionPrice con el mismo valor del Tag UBL (cbc:PriceTypeCode) | Existe mas de un tag cac:AlternativeConditionPrice con el mismo cbc:PriceTypeCode |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Tipo de Precio' | El dato ingresado como atributo @listName es incorrecto. |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listURI` | OBSERV | 4253 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo16' | El dato ingresado como atributo @listURI es incorrecto. |

## 34. Valor referencial unitario por ítem en operaciones gratuitas (no onerosas)

- Nivel: Ítem · Condición: **C** · Tipo: `an..23` · Formato/valor: n(12,10)
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:PricingReference/cac:AlternativeConditionPrice/cbc:PriceAmount (Valor)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2367 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 10 decimales y diferente de cero | El dato ingresado en PriceAmount del Precio de venta unitario por item no cumple con el formato establecido |
|  | ERROR | 3224 | Si no existe en la misma línea un cac:TaxSubtotal con 'Código de tributo por línea' igual a '9996' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0) (Operaciones gratuitas), y 'Código de precio' es '02' (Valor referencial en operaciones no onerosa), el Tag UBL es mayor a 0 (cero). | Si existe 'Valor referencial unitario en operac. no onerosas' con monto mayor a cero, la operacion debe ser gratuita (codigo de tributo 9996) |
|  | ERROR | 3234 | Si existe en la misma línea un cac:TaxSubtotal con 'Código de tributo por línea' igual a '9996' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0) (Operaciones gratuitas), y 'Código de precio' es diferente de '02' (Valor referencial en operaciones no onerosa). | El código de precio '02' es sólo para operaciones gratuitas |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:InvoiceLine/cac:PricingReference/cac:AlternativeConditionPrice/cbc:PriceTypeCode (Código de precio)` | ERROR | 2410 | El valor del Tag UBL es diferente al listado | Se ha consignado un valor invalido en el campo cbc:PriceTypeCode |
|  | ERROR | 2409 | Existe en el mismo ítem otro cac:AlternativeConditionPrice con el mismo valor del Tag UBL (cbc:PriceTypeCode) | Existe mas de un tag cac:AlternativeConditionPrice con el mismo cbc:PriceTypeCode |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Tipo de Precio' | El dato ingresado como atributo @listName es incorrecto. |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listURI` | OBSERV | 4253 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo16' | El dato ingresado como atributo @listURI es incorrecto. |

## 35. Monto total de tributos del ítem

- Nivel: Ítem · Condición: **M** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:TaxTotal/cbc:TaxAmount (Monto total de tributos del ítem)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3195 | No existe el tag cac:InvoiceLine/cac:TaxTotal | El xml no contiene el tag de impuesto por linea (TaxtTotal). |
|  | ERROR | 3021 | Si el Tag UBL existe, el formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en el monto total de impuestos por línea no cumple con el formato establecido |
|  | ERROR | 3292 | Si el Tag UBL existe, el valor del Tag UBL es diferente a la sumatoria de 'Monto de tributo por línea' (cbc:TaxAmount) de los tributos '1000', '1016', '2000', '7152' y '9999', con una tolerancia + -1 | El importe total de impuestos por línea no coincide con la sumatoria de los impuestos por línea. |
|  | ERROR | 3026 | Existe en el mismo ítem más de un tag cac:TaxTotal | El tag cac:TaxTotal no debe repetirse a nivel de Item |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 36. Afectación al IGV por ítem Afectación al IVAP por ítem

- Nivel: Ítem · Condición: **M** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount (Monto base)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3031 | Si el Tag UBL existe, el formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en TaxableAmount de la linea no cumple con el formato establecido |
|  | ERROR | 3272 | Si existe en la misma línea un cac:TaxSubtotal con 'Código de tributo por línea' igual a '2000' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), el valor del tag es diferente de la suma del 'Valor de Venta por ítem' más el 'Monto del tributo de la línea del ISC', con una tolerancia + - 1 | La base imponible a nivel de línea difiere de la información consignada en el comprobante |
|  | ERROR | 3272 | Si no existe en la misma línea un cac:TaxSubtotal con 'Código de tributo por línea' igual a '2000' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), el valor del tag es diferente del 'Valor de Venta por ítem' | La base imponible a nivel de línea difiere de la información consignada en el comprobante |
| `@currencyID (Moneda base)` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount (Monto de tributo por línea de IGV/IVAP)` | ERROR | 2033 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en TaxAmount de la linea no cumple con el formato establecido |
|  | ERROR | 3110 | Si 'Código de tributo por línea' es igual a '9995' o '9997' o '9998', el valor del tag UBL es diferente de 0 | El monto de afectacion de IGV por linea debe ser igual a 0.00 para Exoneradas, Inafectas, Exportación, Gratuitas de exoneradas o Gratuitas de inafectas. |
|  | ERROR | 3111 | Si 'Código de tributo por línea' es igual a '9996' cuyo 'Monto base' es mayor a 'seis centésimas' (cbc:TaxableAmount > 0.06), y la 'Afectación al IGV o IVAP' es '11', '12', '13', '14', '15', '16' o '17', el valor del tag UBL es igual a 0 | El monto de afectación de IGV por linea debe ser diferente a 0.00. |
|  | ERROR | 3110 | Si 'Código de tributo por línea' es igual a '9996' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), y la 'Afectación al IGV o IVAP' es '21', '31', '32', '33', '34', '35', '36', '37' o '40', el valor del tag UBL es diferente de 0 | El monto de afectacion de IGV por linea debe ser igual a 0.00 para Exoneradas, Inafectas, Exportación, Gratuitas de exoneradas o Gratuitas de inafectas. |
|  | ERROR | 3111 | Si 'Código de tributo por línea' es igual a '1000' o '1016' y 'Monto base' mayor a 'seis centésimas' (cbc:TaxableAmount > 0.06), el valor del tag UBL es igual a 0 | El monto de afectación de IGV por linea debe ser diferente a 0.00. |
|  | ERROR | 3103 | Si 'Afectación al IGV o IVAP' es '10','11', '12', '13', '14', '15', '16' o '17', el valor del tag es diferente a la tasa del tributo por el monto base Imponible IGV/IVAP de la línea (con una tolerancia + - 1) | El producto del factor y monto base de la afectación del IGV/IVAP no corresponde al monto de afectacion de linea. |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:Percent (Tasa del IGV o Tasa del IVAP)` | ERROR | 2992 | Si el 'Código de tributo' es diferente de '7152' y no existe el Tag UBL | El XML no contiene el tag de la tasa del tributo de la línea |
|  | ERROR | 3102 | Si el Tag UBL existe, el formato del Tag UBL es diferente de decimal positivo de 3 enteros y hasta 5 decimales y diferente de cero | El dato ingresado como factor de afectacion por linea no cumple con el formato establecido. |
|  | ERROR | 2993 | Si 'Código de tributo por línea' es igual a '9996' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0) y la 'Afectación al IGV o IVAP' es '11', '12', '13', '14', '15', '16' o '17, el valor del tag UBL es igual a 0 | El factor de afectación de IGV por linea debe ser diferente a 0.00. |
|  | ERROR | 2993 | Si 'Código de tributo por línea' es igual a '1000' o '1016', y 'Monto base' mayor a cero (cbc:TaxableAmount > 0), el valor del tag UBL es igual a 0 | El factor de afectación de IGV por linea debe ser diferente a 0.00. |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:TaxExemptionReasonCode (Afectación al IGV o IVAP cuando corresponda)` | ERROR | 2371 | Si 'Código de tributo por línea' es diferente a '2000' (ISC) o '9999' (Otros tributos), cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), y no existe el Tag UBL | El XML no contiene el tag cbc:TaxExemptionReasonCode de Afectacion al IGV |
|  | ERROR | 3050 | Si 'Código de tributo por línea' es igual a '2000' (ISC) o '9999' (Otros tributos), existe el tag UBL | Afectación de IGV no corresponde al código de tributo de la linea. |
|  | ERROR | 2040 | Si 'Código de tributo por línea' es diferente a '2000' (ISC) o '9999' (Otros tributos), cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), el valor del Tag UBL es diferente al listado según su código de tributo. | El tipo de afectacion del IGV es incorrecto |
|  | ERROR | 2642 | Si 'Tipo de operación' es exportación '0200', '0201', '0202', '0203', '0204', '0205', '0206', '0207' o '0208', el valor del tag UBL es diferente a '40'. | Operaciones de exportacion, deben consignar Tipo Afectacion igual a 40 |
|  | ERROR | 2644 | Si 'Afectación al IGV o IVAP' es '17' y 'Monto base' es mayor a cero, y existe otra línea con 'Afectación al IGV o IVAP por ítem' diferente de '17' y 'Monto base' mayor a cero | Comprobante operacion sujeta IVAP solo debe tener ítems con código de afectación del IGV igual a 17 |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Afectacion del IGV' | El dato ingresado como atributo @listName es incorrecto. |
| `@listURI` | OBSERV | 4253 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo07' | El dato ingresado como atributo @listURI es incorrecto. |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:ID (Código de tributo por línea)` | ERROR | 2037 | No existe el Tag UBL o es vacío | El XML no contiene el tag cac:TaxCategory/cac:TaxScheme/cbc:ID del Item |
|  | ERROR | 2036 | El valor del Tag UBL es diferente al listado | El codigo del tributo es invalido |
|  | ERROR | 3067 | Existe en el mismo ítem más de un cac:TaxSubtotal con el mismo valor del Tag UBL (cbc:ID) | El código de tributo no debe repetirse a nivel de item |
|  | ERROR | 3105 | Si 'Tipo de operación' es diferente de '2100', '2101', '2102', '2103', '2104' y '0112', y no existe en el ítem un cac:TaxSubtotal con monto base mayor a cero (cbc:TaxableAmount > 0) y cbc:ID con alguno de los siguientes valores: '1000', '1016', '9995', '9996', '9997' o '9998' | El XML debe contener al menos un tributo por linea de afectacion por IGV |
|  | ERROR | 3223 | En una línea sólo pueden existir las siguientes combinaciones de códigos de tributos con 'Monto base' mayor a cero (cbc:TaxableAmount > 0): - '1000', '2000' y/o '9999' - '1016' y '9999' - '9995' y 9999' - '9996', '2000' y/o '9999' - '9997', '2000 'y/o '9999' - '9998', '2000' y/o '9999' | La combinación de tributos no es permitida |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Codigo de tributos' | El dato ingresado como atributo @schemeName es incorrecto. |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeURI` | OBSERV | 4257 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo05' | El dato ingresado como atributo @schemeURI es incorrecto. |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:Name (Nombre de tributo)` | ERROR | 2996 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe información del nombre de tributo de la línea |
|  | ERROR | 3051 | Si el tag es diferente al 'Nombre del tributo' del listado según el 'Código de tributo por línea' (Catálogo 5) | Nombre de tributo no corresponde al código de tributo de la linea. |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:TaxTypeCode (Código internacional de tributo)` | ERROR | 2377 | Si el tag es diferente al 'Código internacional del tributo' del listado según el 'Código de tributo por línea' (Catálogo 5) | El Name o TaxTypeCode debe corresponder al codigo de tributo del item |

## 37. Sistema de ISC por ítem Afectacion otros tributos por ítem

- Nivel: Ítem · Condición: **C** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount (Monto base)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3031 | Si el Tag UBL existe, el formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en TaxableAmount de la linea no cumple con el formato establecido |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount (Monto del tributo de la línea)` | ERROR | 2033 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en TaxAmount de la linea no cumple con el formato establecido |
|  | ERROR | 3108 | Si el 'Código de tributo por línea' es '2000' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), el valor del tag es diferente a la tasa del tributo por el monto base ISC de la linea (con una tolerancia + - 1) | El producto del factor y monto base de la afectación del ISC no corresponde al monto de afectacion de linea. |
|  | ERROR | 3109 | Si el 'Código de tributo por línea' es '9999' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), el valor del tag es diferente a la tasa del tributo por el monto base Otros tributos de la linea (con una tolerancia + - 1) | El producto del factor y monto base de la afectación de otros tributos no corresponde al monto de afectacion de linea. |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:Percent (Tasa del tributo)` | ERROR | 2992 | Si el 'Código de tributo' es diferente de '7152' y no existe el Tag UBL | El XML no contiene el tag de la tasa del tributo de la línea |
|  | ERROR | 3102 | Si el Tag UBL existe, el formato del Tag UBL es diferente de decimal positivo de 3 enteros y hasta 5 decimales y diferente de cero | El dato ingresado como factor de afectacion por linea no cumple con el formato establecido. |
|  | ERROR | 3104 | Si 'Código de tributo por línea' es igual a '2000' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), el valor del tag UBL es igual a 0 | El factor de afectación de ISC por linea debe ser diferente a 0.00. |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:TierRange (Tipo de sistema de ISC)` | ERROR | 2373 | Si 'Código de tributo por línea' es '2000' (ISC) cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), no existe el Tag UBL | Si existe monto de ISC en el ITEM debe especificar el sistema de calculo |
|  | ERROR | 3210 | Si 'Código de tributo por línea' es diferente '2000' (ISC), existe el Tag UBL | Solo debe consignar sistema de calculo si el tributo es ISC |
|  | ERROR | 2041 | Si 'Código de tributo por línea' es '2000' (ISC) cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), el valor del Tag UBL es diferente al listado | El sistema de calculo del ISC es incorrecto |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:ID (Código de tributo por línea)` | ERROR | 2037 | No existe el Tag UBL o es vacío | El XML no contiene el tag cac:TaxCategory/cac:TaxScheme/cbc:ID del Item |
|  | ERROR | 2036 | El valor del Tag UBL es diferente al listado | El codigo del tributo es invalido |
|  | ERROR | 3067 | Existe en el mismo ítem más de un cac:TaxSubtotal con el mismo valor del Tag UBL (cbc:ID) | El código de tributo no debe repetirse a nivel de item |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Codigo de tributos' | El dato ingresado como atributo @schemeName es incorrecto. |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeURI` | OBSERV | 4257 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo05' | El dato ingresado como atributo @schemeURI es incorrecto. |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:Name (Nombre de tributo)` | ERROR | 2996 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe información del nombre de tributo de la línea |
|  | ERROR | 3051 | Si el tag es diferente al 'Nombre del tributo' del listado según el 'Código de tributo por línea' (Catálogo 5) | Nombre de tributo no corresponde al código de tributo de la linea. |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:TaxTypeCode (Código internacional de tributo)` | ERROR | 2377 | Si el tag es diferente al 'Código internacional del tributo' del listado según el 'Código de tributo por línea' (Catálogo 5) | El Name o TaxTypeCode debe corresponder al codigo de tributo del item |

## 37-A. Impuesto al consumo de bolsas de plástico por ítem

- Nivel: Ítem · Condición: **C** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount (Monto del tributo de la línea)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2033 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en TaxAmount de la linea no cumple con el formato establecido |
|  | OBSERV | 4318 | Si el 'Código de tributo por línea' es '7152' y 'Cantidad de bolsas plásticas' es mayor a cero (cbc:BaseUnitMeasure > 0), el valor del tag es diferente al 'Monto unitario' (cbc:PerUnitAmount) por la 'Cantidad de bolsas de plástico' (cbc:BaseUnitMeasure) | El dato ingresado en el campo cac:TaxSubtotal/cbc:TaxAmount del ítem no coincide con el valor calculado |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cbc:BaseUnitMeasure (Cantidad de bolsas de plástico)` | ERROR | 2892 | El formato del Tag UBL es diferente de entero mayor o igual a cero, y de hasta 5 dígitos | El valor del tag no cumple con el formato establecido |
|  | ERROR | 3237 | Si 'Código de tributo por línea' es igual a '7152' y no existe el Tag UBL | Debe consignar el campo cac:TaxSubtotal/cbc:BaseUnitMeasure a nivel de ítem |
|  | ERROR | 3236 | Si el Tag UBL existe y el valor del Tag UBL es mayor a cero, el valor del tag es diferente de 'Cantidad de unidades por ítem' | El valor ingresado en el campo cac:TaxSubtotal/cbc:BaseUnitMeasure no corresponde al valor esperado |
| `@unitCode` | OBSERV | 4320 | El valor del atributo es diferente de 'NIU' | El dato ingresado como unidad de medida no corresponde al valor esperado |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:PerUnitAmount (Monto unitario)` | ERROR | 2892 | Si el Tag UBL existe, el formato del Tag UBL es diferente de decimal positivo de 3 enteros y hasta 5 decimales y diferente de cero | El valor del tag no cumple con el formato establecido |
|  | ERROR | 3238 | Si 'Código de tributo por línea' es igual a '7152' y 'Cantidad de bolsas de plástico' es mayor a cero (cbc:BaseUnitMeasure > 0), el valor del tag UBL es igual a cero | El valor ingresado en el campo cac:TaxSubtotal/cbc:PerUnitAmount del ítem no corresponde al valor esperado |
|  | OBSERV | 4237 | Si 'Código de tributo por línea' es igual a '7152' y 'Cantidad de bolsas de plástico' es mayor a cero (cbc:BaseUnitMeasure > 0) y 'Tipo de moneda en la cual se emite la factura electrónica' es igual a 'PEN', el valor del tag UBL es diferente de la tasa vigente de ICBPER a la fecha de emisión | La tasa del tributo de la línea no corresponde al valor esperado |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:ID (Código de tributo por línea)` | ERROR | 2037 | No existe el Tag UBL o es vacío | El XML no contiene el tag cac:TaxCategory/cac:TaxScheme/cbc:ID del Item |
|  | ERROR | 2036 | El valor del Tag UBL es diferente al listado | El codigo del tributo es invalido |
|  | ERROR | 3067 | Existe en el mismo ítem más de un cac:TaxSubtotal con el mismo valor del Tag UBL (cbc:ID) | El código de tributo no debe repetirse a nivel de item |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Codigo de tributos' | El dato ingresado como atributo @schemeName es incorrecto. |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeURI` | OBSERV | 4257 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo05' | El dato ingresado como atributo @schemeURI es incorrecto. |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:Name (Nombre de tributo)` | ERROR | 2996 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe información del nombre de tributo de la línea |
|  | ERROR | 3051 | Si el tag es diferente al 'Nombre del tributo' del listado según el 'Código de tributo por línea' (Catálogo 5) | Nombre de tributo no corresponde al código de tributo de la linea. |
| `cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:TaxTypeCode (Código internacional de tributo)` | ERROR | 2377 | Si el tag es diferente al 'Código internacional del tributo' del listado según el 'Código de tributo por línea' (Catálogo 5) | El Name o TaxTypeCode debe corresponder al codigo de tributo del item |

## 38. Valor de venta por ítem

- Nivel: Ítem · Condición: **M** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:InvoiceLine/cbc:LineExtensionAmount`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2370 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en LineExtensionAmount del item no cumple con el formato establecido |
|  | ERROR | 3271 | Si existe en la línea un cac:TaxSubtotal con 'Código de tributo por línea' igual a '9996' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), el importe es diferente al resultado de multiplicar el 'Valor referencial unitario por ítem en operaciones gratuitas (no onerosas)' por 'Cantidad de unidades por ítem', menos los descuentos que afecten la base imponible del ítem ('Código de motivo de descuento' igual a '00') más los cargos que afecten la base imponible del ítem ('Código de motivo de cargo' igual a '47'), con una tolerancia + - 1. | El valor de venta por ítem difiere de los importes consignados. |
|  | ERROR | 3271 | Si no existe en la línea un cac:TaxSubtotal con 'Código de tributo por línea' igual a '9996' cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), el valor difiere del resultado del Valor unitario por ítem por la Cantidad de unidades por ítem, menos los descuentos que afecten la base imponible del ítem ('Código de motivo de descuento' igual a '00') más los cargos que afecten la base imponible del ítem ('Código de motivo de cargo' igual a '47'), con una tolerancia + - 1. | El valor de venta por ítem difiere de los importes consignados. |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 39. Cargo/descuento por ítem

- Nivel: Ítem · Condición: **C** · Tipo: `an5` · Formato/valor: "true" / "false"
- Etiqueta: `/Invoice/cac:InvoiceLine/cac:Allowancecharge/cbc:ChargeIndicator (Indicador de cargo/descuento)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3114 | Si valor del tag es diferente de 'true' para 'código de motivo de cargo' igual a '47' y '48' | El dato ingresado como indicador de cargo/descuento no corresponde al valor esperado. |
|  | ERROR | 3114 | Si valor del tag es diferente 'false' para 'Código de motivo de descuento' igual a '00' y '01' | El dato ingresado como indicador de cargo/descuento no corresponde al valor esperado. |
| `cac:InvoiceLine/cac:Allowancecharge/cbc:AllowanceChargeReasonCode (Código de cargo/descuento)` | ERROR | 3073 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe informacion de codigo de motivo de cargo/descuento por item. |
|  | ERROR | 2954 | El valor del tag es distinto al Catálogo 53 | El valor ingresado como codigo de motivo de cargo/descuento por linea no es valido (catalogo 53) |
|  | OBSERV | 4268 | El valor del tag es diferente de '00', '01', '47' y '48' | El dato ingresado como cargo/descuento no es valido a nivel de ítem. |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Cargo/descuento' | El dato ingresado como atributo @listName es incorrecto. |
| `@listURI` | OBSERV | 4253 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo53' | El dato ingresado como atributo @listURI es incorrecto. |
| `cac:InvoiceLine/cac:Allowancecharge/cbc:MultiplierFactorNumeric (Factor de cargo/descuento)` | ERROR | 3052 | Si el Tag UBL existe, el formato del Tag UBL es diferente de decimal positivo de 3 enteros y hasta 5 decimales y diferente de cero | El factor de cargo/descuento por linea no cumple con el formato establecido. |
| `cac:InvoiceLine/cac:Allowancecharge/cbc:Amount (Monto de cargo/descuento)` | ERROR | 2955 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El formato ingresado en el tag cac:InvoiceLine/cac:Allowancecharge/cbc:Amount no cumple con el formato establecido |
|  | ERROR | 3290 | Si existe el tag 'Código de motivo de cargo/descuento' y existe 'Factor de cargo/descuento' con monto mayor a cero, el importe difiere del resultado de multiplicar 'Monto base del cargo/descuento' por el 'Factor de cargo/descuento', con una tolerancia + - 1. | El valor de cargo/descuento por ítem difiere de los importes consignados. |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:InvoiceLine/cac:Allowancecharge/cbc:BaseAmount (Monto base del cargo/descuento)` | ERROR | 3053 | Si el Tag UBL existe, el formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El Monto base de cargo/descuento por linea no cumple con el formato establecido. |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 40. Monto total de tributos

- Nivel: Global · Condición: **M** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:TaxTotal/cbc:TaxAmount`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2956 | No existe el tag /Invoice/cac:TaxTotal | El Monto total de impuestos es obligatorio |
|  | ERROR | 3020 | Si el Tag UBL existe, el formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en el monto total de impuestos no cumple con el formato establecido |
|  | ERROR | 3294 | Si el Tag UBL existe, el valor del Tag UBL es diferente de la sumatoria de 'Monto de la sumatoria' (cbc:TaxAmount) de los tributos '1000', '1016', '2000', '7152' y '9999', con una tolerancia + - 1 | La sumatoria de impuestos globales no corresponde al monto total de impuestos. |
|  | ERROR | 3024 | Existe a nivel global más de un tag cac:TaxTotal | El tag cac:TaxTotal no debe repetirse a nivel de totales |
|  | ERROR | 2638 | Si existe alguna línea (/Invoice/cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal) con 'Monto base' mayor a cero (cbc:TaxableAmount) para los tributos '1000', '1016', '9995', '9996', '9997' o '9998', y no existe su respectivo tag de totales del tributo (/Invoice/cac:TaxTotal/cac:TaxSubtotal con cbc:ID igual al tributo de la línea) | Si tiene operaciones de un tributo en alguna línea, debe consignar el tag del total del tributo |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 41 42 43. Total valor de venta - exportación Total valor de venta - operaciones inafectas Total valor de venta - operaciones exoneradas

- Nivel: Global · Condición: **C** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount (Total valor de venta)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3003 | Si el 'Código de tributo' es diferente de '7152' y no existe el Tag UBL | El XML no contiene el tag o no existe información de total valor de venta globales |
|  | ERROR | 2999 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en el total valor de venta globales no cumple con el formato establecido |
|  | ERROR | 3273 | Si el 'Código de tributo' es '9995', el valor del Tag UBL es diferente a la sumatoria de 'Valor de venta por ítem' (cbc:LineExtensionAmount) que correspondan a ítems de operaciones de exportación con 'Código de tributo de línea' igual a '9995' y cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), con una tolerancia + - 1 | La sumatoria del total valor de venta - Exportaciones de línea no corresponden al total |
|  | ERROR | 3275 | Si el 'Código de tributo' es '9997', el valor del Tag UBL es diferente a la sumatoria de 'Valor de venta por ítem' (cbc:LineExtensionAmount) que correspondan a ítems de operaciones exoneradas con 'Código de tributo de línea' igual a '9997' y cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount>0), menos los 'Montos de Descuentos globales' por anticipos exonerados (Código '05'), con una tolerancia + - 1 | La sumatoria del total valor de venta - operaciones exoneradas de línea no corresponden al total |
|  | ERROR | 3274 | Si el 'Código de tributo' es '9998', el valor del Tag UBL es diferente a la sumatoria de 'Valor de venta por ítem' (cbc:LineExtensionAmount) que correspondan a ítems de operaciones inafectas con 'Código de tributo de línea' igual a '9998' y cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount>0), menos los 'Montos de Descuentos globales' por anticipos inafectos (Código '06'), con una tolerancia + - 1 | La sumatoria del total valor de venta - operaciones inafectas de línea no corresponden al total |
|  | ERROR | 3283 | Si existe 'Código de leyenda' igual a '2001', no existe el ‘Total valor de venta de operaciones exoneradas’ (cbc:TaxableAmount con 'Código de tributo' igual a '9997') o existe con valor igual a 0 (cero) | Si se utiliza la leyenda con código 2001, el total de operaciones exoneradas debe ser mayor a 0.00 |
|  | ERROR | 3284 | Si existe 'Código de leyenda' igual a '2002', no existe el ‘Total valor de venta de operaciones exoneradas’ (cbc:TaxableAmount con 'Código de tributo' igual a '9997') o existe con valor igual a 0 (cero) | Si se utiliza la leyenda con código 2002, el total de operaciones exoneradas debe ser mayor a 0.00 |
|  | ERROR | 3285 | Si existe 'Código de leyenda' igual a '2003', no existe el ‘Total valor de venta de operaciones exoneradas’ (cbc:TaxableAmount con 'Código de tributo' igual a '9997') o existe con valor igual a 0 (cero) | Si se utiliza la leyenda con código 2003, el total de operaciones exoneradas debe ser mayor a 0.00 |
|  | ERROR | 3289 | Si existe 'Código de leyenda' igual a '2008', no existe el ‘Total valor de venta de operaciones exoneradas’ (cbc:TaxableAmount con 'Código de tributo' igual a '9997') o existe con valor igual a 0 (cero) | Si se utiliza la leyenda con código 2008, el total de operaciones exoneradas debe ser mayor a 0.00 |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount (Importe del tributo)` | ERROR | 2048 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en TaxAmount no cumple con el formato establecido |
|  | ERROR | 3000 | Si el Tag UBL existe, el valor del Tag Ubl es diferente de 0 (cero), cuando el 'Código de tributo' es '9995', '9997' y '9998' | El monto total del impuestos sobre el valor de venta de operaciones gratuitas/inafectas/exoneradas debe ser igual a 0.00 |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:ID (Código de tributo)` | ERROR | 3059 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe información de código de tributo. |
|  | ERROR | 3007 | El valor del Tag UBL es diferente al código del tributo del listado | El dato ingresado como codigo de tributo global no corresponde al valor esperado. |
|  | ERROR | 3068 | Existe a nivel global más de un cac:TaxSubtotal con el mismo valor del Tag UBL (cbc:ID) | El código de tributo no debe repetirse a nivel de totales |
|  | ERROR | 3107 | Si 'Tipo de operación' es de exportación '0200' o '0201' o '0202' o '0203' o '0204' o '0205' o '0206' o '0207' o '0208' y existe un ID '9997' o '9998' a nivel global | El dato ingresado como codigo de tributo global es invalido para tipo de operación. |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Codigo de tributos' | El dato ingresado como atributo @schemeName es incorrecto. |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeURI` | OBSERV | 4257 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo05' | El dato ingresado como atributo @schemeURI es incorrecto. |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:Name (Nombre de tributo)` | ERROR | 2054 | No existe el Tag UBL o es vacío | El XML no contiene el tag TaxScheme Name de impuestos globales |
|  | ERROR | 2964 | Si el tag es diferente al 'Nombre del tributo' del listado según el 'Código de tributo' (Catálogo 5) | El valor del tag nombre del tributo no corresponde al esperado. |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:TaxTypeCode (Código internacional de tributo)` | ERROR | 2052 | No existe el Tag UBL o es vacío | El XML no contiene el tag código de tributo internacional de impuestos globales |
|  | ERROR | 2961 | Si el tag es diferente al 'Código internacional del tributo' del listado según el 'Código de tributo' (Catálogo 5) | El valor del tag codigo de tributo internacional no corresponde al esperado. |

## 44 45. Total valor de venta - operaciones gratuitas Sumatoria de tributos de operaciones gratuitas

- Nivel: Global · Condición: **C** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount (Total valor de venta - operaciones gratuitas)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2999 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en el total valor de venta globales no cumple con el formato establecido |
|  | ERROR | 3276 | Si 'Código de tributo' es '9996', el valor del Tag UBL es diferente a la sumatoria de 'Valor de venta por item' (cbc:LineExtensionAmount) que correspondan a ítems de operaciones gratuitas con 'Código de tributo por línea' igual a '9996' y cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), con una tolerancia + - 1 | La sumatoria del total valor de venta - operaciones gratuitas de línea no corresponden al total |
|  | ERROR | 2641 | Si 'Código de tributo' es '9996' (Gratuita) y existe una línea con 'Valor referencial unitario por ítem en operaciones gratuitas (no onerosas)' ('Código de precio' igual a '02') con monto mayor a cero, el valor del Tag UBL es igual a 0 (cero) | Operacion gratuita, debe consignar Total valor venta - operaciones gratuitas mayor a cero |
|  | ERROR | 2416 | Si 'Código de tributo' es '9996' (Gratuita) y 'Código de leyenda' es '1002', el valor del Tag UBL es igual a 0 (cero) | Si existe leyenda Transferencia Gratuita debe consignar Total Valor de Venta de Operaciones Gratuitas |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount (Sumatoria de tributos de operaciones gratuitas)` | ERROR | 2048 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en TaxAmount no cumple con el formato establecido |
|  | ERROR | 3302 | Si 'Código de tributo' es '9996', el valor del Tag UBL es diferente de la sumatoria de 'Monto de IGV' (cbc:TaxAmount) que correspondan a ítems de operaciones gratuitas con 'Código de tributo por línea' igual a '9996' y cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount>0), con una tolerancia + - 1 | La sumatoria de los IGV de operaciones gratuitas de la línea (codigo tributo 9996) no corresponden al total |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:ID (Código de tributo)` | ERROR | 3059 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe información de código de tributo. |
|  | ERROR | 3007 | El valor del Tag UBL es diferente al código del tributo del listado | El dato ingresado como codigo de tributo global no corresponde al valor esperado. |
|  | ERROR | 3068 | Existe a nivel global más de un cac:TaxSubtotal con el mismo valor del Tag UBL (cbc:ID) | El código de tributo no debe repetirse a nivel de totales |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Codigo de tributos' | El dato ingresado como atributo @schemeName es incorrecto. |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeURI` | OBSERV | 4257 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo05' | El dato ingresado como atributo @schemeURI es incorrecto. |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:Name (Nombre de tributo)` | ERROR | 2054 | No existe el Tag UBL o es vacío | El XML no contiene el tag TaxScheme Name de impuestos globales |
|  | ERROR | 2964 | Si el tag es diferente al 'Nombre del tributo' del listado según el 'Código de tributo' (Catálogo 5) | El valor del tag nombre del tributo no corresponde al esperado. |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:TaxTypeCode (Código internacional de tributo)` | ERROR | 2052 | No existe el Tag UBL o es vacío | El XML no contiene el tag código de tributo internacional de impuestos globales |
|  | ERROR | 2961 | Si el tag es diferente al 'Código internacional del tributo' del listado según el 'Código de tributo' (Catálogo 5) | El valor del tag codigo de tributo internacional no corresponde al esperado. |

## 46 47. Total valor de venta - operaciones gravadas (IGV/IVAP) Sumatoria de IGV/IVAP

- Nivel: Global · Condición: **M** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount (Total valor de venta operaciones gravadas)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3003 | Si el 'Código de tributo' es diferente de '7152' y no existe el Tag UBL | El XML no contiene el tag o no existe información de total valor de venta globales |
|  | ERROR | 2999 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en el total valor de venta globales no cumple con el formato establecido |
|  | ERROR | 3277 | Si 'Código de tributo' es '1000' y el Tag UBL existe, el valor del Tag UBL es diferente a la sumatoria de 'Valor de venta por item' (cbc:LineExtensionAmount) que correspondan a ítems de operaciones gravadas con el IGV con 'Código de tributo por línea' igual a '1000' y cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), menos los 'Monto de descuento global' que afectan la base imponible ('Código de motivo de descuento' igual a '02' y '04') más 'Montos de cargo global' que afectan la base imponible ('Código de motivo de cargo' igual a '49'), con una tolerancia + - 1 | La sumatoria del total valor de venta - operaciones gravadas de línea no corresponden al total |
|  | ERROR | 3293 | Si 'Código de tributo' es '1016' y el Tag UBL existe, el valor del Tag UBL es diferente a la sumatoria de 'Valor de venta por item' (cbc:LineExtensionAmount) que correspondan a ítems de operaciones gravadas con el IVAP con 'Código de tributo por línea' igual a '1016' y cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), menos los 'Monto de descuento global' que afectan la base imponible ('Código de motivo de descuento' igual a '02' y '04'), más los 'Monto de cargo global' que afectan la base ('Código de motivo de cargo' igual a '49'), con una tolerancia + - 1 | La sumatoria del total valor de venta - IVAP de línea no corresponden al total |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount (Monto de la sumatoria de IGV/IVAP según corresponda)` | ERROR | 2048 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en TaxAmount no cumple con el formato establecido |
|  | ERROR | 3291 | Si 'Código de tributo' es '1000', el valor del Tag Ubl es diferente al resultado de multiplicar la sumatoria de los 'Monto base' (cbc:TaxableAmount) de los ítems con 'Código de tributo por línea' igual a '1000', menos 'Monto de descuentos' globales que afectan la base (Código '02' y '04'), más los 'Montos de cargos' globales que afectan la base (Código 49), menos los 'anticipos ISC' (Codigo 20) por la tasa vigente al IGV (18.00 o 10.50) a la fecha de emisión, con una tolerancia + - 1 *Nota: Dado que la tasa vigente del IGV es 10.5% y 18%, la validación debe cumplir realizando el cálculo según la tasa consignada en las líneas | El cálculo del IGV es Incorrecto |
|  | ERROR | 3462 | Si existe alguna línea con ('Código de tributo por línea' igual a '1000' y 'Monto base' (cbc:TaxableAmount) mayor a cero) o ('Código de tributo por línea' igual a '9996' y 'Afectación del IGV por ítem' igual a '11', '12', '13', '14', '15' o '16' y 'Monto base' (cbc:TaxableAmount) mayor a cero), y diferente tasa de tributo (cbc:Percent) *Nota: Todas las líneas afectas al IGV deben tener la misma tasa vigente. | La tasa del IGV debe ser la misma en todas las líneas o ítems del documento y debe corresponder con una tasa vigente. |
|  | OBSERV | 4439 | Si la "Tasa del IGV" (/Invoice/cac:InvoiceLine/cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:Percent) es igual a 10.5, no existe ind_padron igual a "01" en el listado para el "Número de RUC" del Emisor y "Fecha de emisión" del comprobante comprendida en el rango de vigencia | El emisor no se encuentra en el Padrón de Tasa especial del IGV - Restaurantes y hoteles |
|  | ERROR | 3295 | Si 'Código de tributo' es '1016', el valor del Tag UBL es diferente al resultado de multiplicar la sumatoria de los 'Monto base' (cbc:TaxableAmount) de los ítems con 'Código de tributo por línea' igual a '1016', menos los 'Monto de descuentos' globales que afectan la base ('Código de motivo de descuento' igual a '02' y '04'), más los 'Monto de cargos' globales que afectan la base ('Código de motivo de cargo' igual a '49') por la tasa vigente del IVAP, con una tolerancia + - 1 | El importe del IVAP no corresponden al determinado por la informacion consignada. |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:ID (Código de tributo)` | ERROR | 3059 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe información de código de tributo. |
|  | ERROR | 3007 | El valor del Tag UBL es diferente al código del tributo del listado | El dato ingresado como codigo de tributo global no corresponde al valor esperado. |
|  | ERROR | 3068 | Existe a nivel global más de un cac:TaxSubtotal con el mismo valor del Tag UBL (cbc:ID) | El código de tributo no debe repetirse a nivel de totales |
|  | ERROR | 3107 | Si 'Tipo de operación' es de exportación '0200' o '0201' o '0202' o '0203' o '0204' o '0205' o '0206' o '0207' o '0208' y existe un ID '1000' o '1016' a nivel global | El dato ingresado como codigo de tributo global es invalido para tipo de operación. |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Codigo de tributos' | El dato ingresado como atributo @schemeName es incorrecto. |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeURI` | OBSERV | 4257 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo05' | El dato ingresado como atributo @schemeURI es incorrecto. |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:Name (Nombre de tributo)` | ERROR | 2054 | No existe el Tag UBL o es vacío | El XML no contiene el tag TaxScheme Name de impuestos globales |
|  | ERROR | 2964 | Si el tag es diferente al 'Nombre del tributo' del listado según el 'Código de tributo' (Catálogo 5) | El valor del tag nombre del tributo no corresponde al esperado. |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:TaxTypeCode (Código internacional de tributo)` | ERROR | 2052 | No existe el Tag UBL o es vacío | El XML no contiene el tag código de tributo internacional de impuestos globales |
|  | ERROR | 2961 | Si el tag es diferente al 'Código internacional del tributo' del listado según el 'Código de tributo' (Catálogo 5) | El valor del tag codigo de tributo internacional no corresponde al esperado. |

## 48 49 49-A. Sumatoria ISC Sumatoria otros tributos Sumatoria ICBPER

- Nivel: Global · Condición: **C** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount (Monto base)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3003 | Si el 'Código de tributo' es diferente de '7152' y no existe el Tag UBL | El XML no contiene el tag o no existe información de total valor de venta globales |
|  | ERROR | 2999 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en el total valor de venta globales no cumple con el formato establecido |
|  | ERROR | 3296 | Si 'Código de tributo' es '2000', si el Tag UBL existe y el valor del Tag UBL es diferente a la sumatoria de los 'Monto base' (cbc:TaxableAmount) de los ítems con 'Código de tributo por línea' igual a '2000' y que no correspondan a una operación gratuita (*), con una tolerancia + - 1. (*) No considerar en la sumatoria aquellas líneas que tienen un 'Código de tributo por línea' igual a '9996' con monto base mayor a cero (cbc:TaxableAmount > 0) | La sumatoria del monto base - ISC de línea no corresponden al total |
|  | ERROR | 3297 | Si existe el Tag y el 'Código de tributo' es '9999', el valor del Tag UBL es diferente a la sumatoria de los 'Montos base' (cbc:TaxableAmount) de los ítems con 'Código de tributo por línea' igual a '9999' | La sumatoria del monto base - Otros tributos de línea no corresponden al total |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount (Monto de la sumatoria)` | ERROR | 2048 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en TaxAmount no cumple con el formato establecido |
|  | ERROR | 3298 | Si 'Código de tributo' es '2000', el valor del Tag Ubl es diferente de la sumatoria de los 'Monto de tributo de la línea' (cbc:TaxAmount) de los ítems con 'Código de tributo por línea' igual a '2000' y que no correspondan a una operación gratuita (*) menos los 'Anticipo de ISC' ('Código de motivo de descuento' igual a '20'), con una tolerancia + - 1. (*) No considerar en la sumatoria aquellas líneas que tienen un 'Código de tributo por línea' igual a '9996' con monto base mayor a cero (cbc:TaxableAmount > 0) | La sumatoria del total del importe del tributo ISC de línea no corresponden al total |
|  | ERROR | 3306 | Si 'Código de tributo' es '7152', el valor del Tag Ubl es diferente de la sumatoria de los 'Monto del tributo de la línea' (cbc:TaxAmount) de los ítems con 'Código de tributo por línea' igual a '7152' | La sumatoria del total del importe del tributo ICBPER de línea no corresponden al total |
|  | ERROR | 2949 | Si 'Código de tributo' es '7152' y la 'Fecha de emisión' es menor a '2019-08-01', el valor del Tag Ubl es mayor a cero | El impuesto ICBPER no se encuentra vigente |
|  | ERROR | 3299 | Si 'Código de tributo' es '9999', el valor del Tag Ubl es diferente de la sumatoria de los 'Monto del tributo de la línea' (cbc:TaxAmount) de los ítems con 'Código de tributo por línea' igual a '9999', con una tolerancia + - 1 | La sumatoria del total del importe del tributo Otros tributos de línea no corresponden al total |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:ID (Código de tributo)` | ERROR | 3059 | No existe el Tag UBL o es vacío | El XML no contiene el tag o no existe información de código de tributo. |
|  | ERROR | 3007 | El valor del Tag UBL es diferente al código del tributo del listado | El dato ingresado como codigo de tributo global no corresponde al valor esperado. |
|  | ERROR | 3068 | Existe a nivel global más de un cac:TaxSubtotal con el mismo valor del Tag UBL (cbc:ID) | El código de tributo no debe repetirse a nivel de totales |
|  | ERROR | 3107 | Si 'Tipo de operación' es de exportación '0200' o '0201' o '0202' o '0203' o '0204' o '0205' o '0206' o '0207' o '0208' y existe un ID '2000' o '9999' a nivel global | El dato ingresado como codigo de tributo global es invalido para tipo de operación. |
|  | ERROR | 2650 | Si 'Código de tributo' es '2000' y 'Monto base' es mayor a cero, y existe un ítem con código de 'Afectación al IGV o IVAP' con valor '17' (IVAP) cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0) | Factura de operacion sujeta al IVAP , no debe consignar valor para ISC o debe ser 0 |
| `@schemeName` | OBSERV | 4255 | Si existe el atributo, el valor ingresado es diferente a 'Codigo de tributos' | El dato ingresado como atributo @schemeName es incorrecto. |
| `@schemeAgencyName` | OBSERV | 4256 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @schemeAgencyName es incorrecto. |
| `@schemeURI` | OBSERV | 4257 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo05' | El dato ingresado como atributo @schemeURI es incorrecto. |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:Name (Nombre de tributo)` | ERROR | 2054 | No existe el Tag UBL o es vacío | El XML no contiene el tag TaxScheme Name de impuestos globales |
|  | ERROR | 2964 | Si el tag es diferente al 'Nombre del tributo' del listado según el 'Código de tributo' (Catálogo 5) | El valor del tag nombre del tributo no corresponde al esperado. |
| `cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cac:TaxScheme/cbc:TaxTypeCode (Código internacional de tributo)` | ERROR | 2052 | No existe el Tag UBL o es vacío | El XML no contiene el tag código de tributo internacional de impuestos globales |
|  | ERROR | 2961 | Si el tag es diferente al 'Código internacional del tributo' del listado según el 'Código de tributo' (Catálogo 5) | El valor del tag codigo de tributo internacional no corresponde al esperado. |

## 50. Cargos y/o descuentos globales

- Nivel: Global · Condición: **C** · Tipo: `an..5` · Formato/valor: "true" / "false"
- Etiqueta: `/Invoice/cac:AllowanceCharge/cbc:ChargeIndicator (Indicador de cargo/descuento)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3114 | Si valor del tag es diferente de 'true' para 'Código de motivo de cargo' igual a '45', '46', '49', '50', '51', '52' y '53' | El dato ingresado como indicador de cargo/descuento no corresponde al valor esperado. |
|  | ERROR | 3114 | Si valor del tag es diferente de 'false' para 'Código de motivo de descuento' igual a '02', '03', '04', '05', '06' y '20' | El dato ingresado como indicador de cargo/descuento no corresponde al valor esperado. |
| `cac:AllowanceCharge/cbc:AllowanceChargeReasonCode (Código de motivo de cargo/descuento)` | ERROR | 3072 | Si existe 'Indicador de cargo/descuento', y no existe el Tag UBL o es vacío | El XML no contiene el tag o no existe informacion de codigo de motivo de cargo/descuento global. |
|  | OBSERV | 4291 | El valor del tag es igual a '00', '01', '47' o '48' | El dato ingresado como cargo/descuento no es valido a nivel global. |
|  | ERROR | 3071 | El valor del tag es distinto al Catálogo 53 | El dato ingresado como codigo de motivo de cargo/descuento global no es valido (catalogo nro 53) |
| `@listAgencyName` | OBSERV | 4251 | Si existe el atributo, el valor ingresado es diferente a 'PE:SUNAT' | El dato ingresado como atributo @listAgencyName es incorrecto. |
| `@listName` | OBSERV | 4252 | Si existe el atributo, el valor ingresado es diferente a 'Cargo/descuento' | El dato ingresado como atributo @listName es incorrecto. |
| `@listURI` | OBSERV | 4253 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo53' | El dato ingresado como atributo @listURI es incorrecto. |
| `cac:AllowanceCharge/cbc:MultiplierFactorNumeric (Factor de cargo/descuento)` | ERROR | 3025 | Si el Tag UBL existe, el formato del Tag UBL es diferente de decimal positivo de 3 enteros y hasta 5 decimales y diferente de cero | El dato ingresado en factor de cargo o descuento global no cumple con el formato establecido. |
| `cac:AllowanceCharge/cbc:Amount (Monto del cargo/descuento global)` | ERROR | 2968 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en cac:AllowanceCharge/cbc:Amount no cumple con el formato establecido. |
|  | ERROR | 3307 | Si existe el tag 'Código de motivo de cargo/descuento' y existe 'Factor de cargo/descuento' con monto mayor a cero, el importe difiere del resultado de multiplicar 'Monto base del cargo/descuento' por el 'Factor de cargo/descuento', con una tolerancia + - 1. | El valor de cargo/descuento global difiere de los importes consignados |
|  | ERROR | 3282 | Si existe el tag 'Código de motivo de cargo/descuento' con valor igual a '04', '05', '06' o '20', el valor del tag UBL es mayor a cero, y el 'Total de anticipos' no existe o es cero (cac:LegalMonetaryTotal/cbc:PrepaidAmount) | Si se informa descuentos globales por anticipo debe existir 'Total de anticipos' con monto mayor a cero |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:AllowanceCharge/cbc:BaseAmount (Monto base del cargo/descuento)` | ERROR | 3016 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en base monto por cargo/descuento globales no cumple con el formato establecido |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 51. Sumatoria otros descuentos (que no afectan la base imponible del IGV)

- Nivel: Global · Condición: **C** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:LegalMonetaryTotal/cbc:AllowanceTotalAmount`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2065 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en el campo Total Descuentos no cumple con el formato establecido |
|  | ERROR | 3300 | El valor del tag es diferente a la sumatoria de los 'Montos de descuentos' de línea que no afectan la base (con 'Código de motivo de descuento' igual a '01') y los 'Montos de descuentos' globales que no afectan la base (con 'Código de motivo de descuento' igual a '03' y '63'), con una tolerancia de + - 1 | La sumatoria consignados en descuentos globales no corresponden al total. |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 52. Sumatoria otros cargos (que no afectan la base imponible del IGV)

- Nivel: Global · Condición: **C** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:LegalMonetaryTotal/cbc:ChargeTotalAmount`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2064 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en ChargeTotalAmount no cumple con el formato establecido |
|  | ERROR | 3301 | El valor del tag es diferente a la sumatoria de los 'Montos de cargos' de línea que no afectan la base (con 'Código de motivo de cargo' igual a '48') y los 'Montos de cargos' globales que no afectan la base (con 'Código de motivo de cargo' igual a '45, '46' y '50'), con una tolerancia de + - 1 | La sumatoria consignados en cargos globales no corresponden al total |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 53. Importe total de la venta, cesión en uso o del servicio prestado

- Nivel: Global · Condición: **M** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:LegalMonetaryTotal/cbc:PayableAmount`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 2062 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en PayableAmount no cumple con el formato establecido |
|  | ERROR | 3280 | Si el valor del tag difiere de la sumatoria del 'Total precio de venta' más 'Sumatoria otros cargos (que no afectan la base imponible del IGV)' menos 'Sumatoria otros descuentos (que no afectan la base imponible del IGV)' menos 'Total anticipos' de corresponder y más 'Monto de redondeo del importe total', con una tolerancia + - 1. | El importe total del comprobante no coincide con el valor calculado |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 54. Total valor de venta

- Nivel: Global · Condición: **M** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:LegalMonetaryTotal/cbc:LineExtensionAmount`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3288 | Si el Tag UBL no existe | Debe consignar el Total Valor de Venta |
|  | ERROR | 2031 | Si existe el tag, el formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en total valor de venta no cumple con el estandar |
|  | ERROR | 3278 | El valor del tag es diferente de la sumatoria del 'Valor de venta por ítem' (cbc:LineExtensionAmount) de los ítems con 'Código de tributo por línea' igual a '1000', '1016', '9995', '9997' y '9998' y cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), menos 'Montos de descuentos globales' que afectan la base ('Código de motivo de descuento' igual a '02') más 'Montos de cargos globales' que afectan la base ('Código de motivo de cargo' igual a '49'), con una tolerancia de + - 1 | La sumatoria de valor de venta no corresponde a los importes consignados |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 55. Total precio de venta (Subtotal de la factura)

- Nivel: Global · Condición: **M** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:LegalMonetaryTotal/cbc:TaxInclusiveAmount`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3305 | Si el Tag UBL no existe | Debe consignar el Total Precio de Venta |
|  | ERROR | 3019 | Si existe el tag, el formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales y diferente de cero | El dato ingresado en total precio de venta no cumple con el formato establecido |
|  | ERROR | 3279 | Si existe el Tag UBL, y no es una factura sujeta al IVAP*, y el valor es diferente de la sumatoria de 'Total valor de venta' más 'Sumatoria ISC' más los 'Anticipos de ISC' ('Código de motivo de descuento' igual a '20') más 'Sumatoria Otros Tributos' más 'Sumatoria ICBPER' más el resultado de: Multiplicar la sumatoria de los 'Monto base' de las líneas (cbc:TaxableAmount) con 'Código de tributo por línea' igual a '1000', menos 'Monto de descuentos' globales que afectan la base (Código '02'), más los 'Montos de cargos' globales que afectan la base (Código '49') por la tasa vigente del IGV (18.00 o 10.50) a la fecha de emisión, con una tolerancia + - 1 * Se entiende que la factura no está sujeta al IVAP si no existe ninguna línea afecta al IVAP, es decir, no debe existir en la línea un cac:TaxSubtotal con cbc:ID igual a '1016' y cbc:TaxableAmount mayor a cero. *Nota: se debe hacer la comprobación según la tasa indicada en la línea | La sumatoria del Total del valor de venta más los impuestos no concuerda con la base imponible |
|  | ERROR | 3279 | Si existe el Tag UBL, y es una factura sujeta al IVAP*, y el valor es diferente de la sumatoria de 'Total valor de venta' más 'Sumatoria Otros Tributos' más 'Sumatoria ICBPER' más el resultado de: Multiplicar la sumatoria de los 'Monto base' de las líneas (cbc:TaxableAmount) con 'Código de tributo por línea' igual a '1016', menos 'Monto de descuentos' globales que afectan la base (Código '02'), más los 'Montos de cargos' globales que afectan la base (Código '49') por la tasa vigente del IVAP a la fecha de emisión, con una tolerancia + - 1 * Se entiende que esta sujeta al IVAP si las líneas son afectas al IVAP (cbc:ID igual a '1016' y cbc:TaxableAmount mayor a cero) | La sumatoria del Total del valor de venta más los impuestos no concuerda con la base imponible |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 56. Monto de redondeo del importe total

- Nivel: Global · Condición: **C** · Tipo: `an..15` · Formato/valor: n(12,2)
- Etiqueta: `/Invoice/cac:LegalMonetaryTotal/cbc:PayableRoundingAmount`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3303 | Si existe el tag UBL, el valor absoluto es mayor a 1 | El monto para el redondeo del Importe Total excede el valor permitido |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor es diferente al ingresado en 'Tipo de moneda' | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 57. Leyenda

- Nivel: Global · Condición: **C** · Tipo: `an4` · Formato/valor: (Catálogo N.° 52)
- Etiqueta: `/Invoice/cbc:Note@languageLocaleID (Código de la leyenda)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3027 | Si el atributo existe, el valor del atributo no existe en el listado | El valor del atributo no se encuentra en el catálogo |
|  | ERROR | 3014 | El valor del atributo se repite en el comprobante | El codigo de leyenda no debe repetirse en el comprobante. |
|  | OBSERV | 4264 | Si existe una línea con código de 'Afectación al IGV o IVAP' con valor '17' (IVAP) cuyo 'Monto base' es mayor a cero (cbc:TaxableAmount > 0), y no existe código de leyenda igual a '2007' | El XML no contiene el codigo de leyenda 2007 para el tipo de operación IVAP |
|  | OBSERV | 4265 | Si 'Tipo de operación' es '1001 Operación Sujeta a Detracción', y no existe código de leyenda igual a '2006' | El XML no contiene el codigo de leyenda 2006 para tipo de operación de detracciones |
|  | OBSERV | 4265 | Si 'Tipo de operación' es '1002 - Operación Sujeta a Detracción- Recursos Hidrobiológicos', y no existe código de leyenda igual a '2006' | El XML no contiene el codigo de leyenda 2006 para tipo de operación de detracciones |
|  | OBSERV | 4265 | Si 'Tipo de operación' es '1003 - Operación Sujeta a Detracción- Servicios de Transporte - Pasajeros', y no existe código de leyenda igual a '2006' | El XML no contiene el codigo de leyenda 2006 para tipo de operación de detracciones |
|  | OBSERV | 4265 | Si 'Tipo de operación' es '1004 - Operación Sujeta a Detracción- Servicios de Transporte - Carga', y no existe código de leyenda igual a '2006' | El XML no contiene el codigo de leyenda 2006 para tipo de operación de detracciones |
|  | OBSERV | 4266 | Si existe Dirección del lugar en el que se entrega el bien (tag Dirección completa y detallada) y no existe código de leyenda igual a '2005' | El XML no contiene el codigo de leyenda 2005 para el tipo de operación Venta itinerante |
| `cbc:Note (Descripción de la leyenda)` | ERROR | 3006 | Si el formato del Tag UBL es diferente a alfanumérico de 1 a 200 caractéres (se considera cualquier carácter incluido espacio, no se permite ningún otro "whitespace character": salto de línea, tab, fin de línea, etc.) | El dato ingresado en descripcion de leyenda no cumple con el formato establecido. |

## 58. Tipo de operación

- Nivel: Global · Condición: **M** · Tipo: `an4` · Formato/valor: (Catálogo N.° 51)
- Etiqueta: `/Invoice/cbc:InvoiceTypeCode@listID`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3205 | Si no existe el atributo o es vacío | Debe consignar el tipo de operación |
|  | ERROR | 3206 | Si valor del atributo es diferente al listado (catálogo 51) según el 'Tipo de documento' | El dato ingresado como tipo de operación no corresponde a un valor esperado (catálogo nro. 51) |
|  | ERROR | 1080 | Si tipo de operación es '2100' o '2101' o '2102' o '2103' o '2104' o '0112' y Número de RUC se encuentra afiliado al 'SEE-Empresas supervisadas' | Debe enviar su comprobante por el SEE-Empresas supervisadas |
| `@name` | OBSERV | 4260 | Si existe el atributo, el valor ingresado es diferente a 'Tipo de Operacion' | El dato ingresado como atributo @name es incorrecto. |
| `@listSchemeURI` | OBSERV | 4261 | Si existe el atributo, el valor ingresado es diferente a 'urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo51' | El dato ingresado como atributo @listSchemeURI es incorrecto. |

## 174. Forma de pago

- Nivel: Global · Condición: **C** · Tipo: `a9` · Formato/valor: "FormaPago"
- Etiqueta: `/Invoice/cac:PaymentTerms/cbc:ID (Indicador)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3244 | No existe al menos un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' * Validación a partir del 01/01/2022 es ERROR | Debe consignar la informacion del tipo de transaccion del comprobante |
| `cac:PaymentTerms/cbc:PaymentMeansID (Forma de pago)` | ERROR | 3245 | Si el 'Indicador' es 'FormaPago' y no existe el tag UBL * Validación a partir del 01/01/2022 es ERROR | Debe informar si el tipo de transaccion es al Contado o al Credito |
|  | ERROR | 3246 | Si el 'Indicador' es 'FormaPago', el valor del tag es diferente de: - Contado - Credito - Cuota[0-9]{3} * Validación a partir del 01/01/2022 es ERROR | El tipo de transaccion o el identificador de la cuota no cumple con el formato esperado |
|  | ERROR | 3247 | Si existe más de un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y con valor del tag 'Contado' y también existe tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y con valor del tag 'Credito' * Validación a partir del 01/01/2022 es ERROR | El tipo de transaccion no puede ser a la vez al Contado y al Credito |
|  | ERROR | 3248 | Si existe más de un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y con el mismo valor del tag cbc:PaymentMeansID (se repite) * Validación a partir del 01/01/2022 es ERROR | El tipo de transaccion o el identificador de la cuota no debe repetirse en el comprobante |

## 175. Forma de pago Monto neto pendiente de pago

- Nivel: Global · Condición: **C** · Tipo: `an9` · Formato/valor: "FormaPago"
- Etiqueta: `/Invoice/cac:PaymentTerms/cbc:ID (Indicador)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3244 | No existe al menos un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' * Validación a partir del 01/01/2022 es ERROR | Debe consignar la informacion del tipo de transaccion del comprobante |
| `cac:PaymentTerms/cbc:PaymentMeansID (Forma de pago)` | ERROR | 3245 | Si el 'Indicador' es 'FormaPago' y no existe el tag UBL * Validación a partir del 01/01/2022 es ERROR | Debe informar si el tipo de transaccion es al Contado o al Credito |
|  | ERROR | 3461 | Si existe más de un tag cbc:PaymentMeansID dentro del mismo cac:PaymentTerms | La forma de pago y/o número de cuota no pueden estar contenidos en el mismo cac:PaymentTerms |
|  | ERROR | 3246 | Si el 'Indicador' es 'FormaPago', el valor del tag es diferente de: - Contado - Credito - Cuota[0-9]{3} * Validación a partir del 01/01/2022 es ERROR | El tipo de transaccion o el identificador de la cuota no cumple con el formato esperado |
|  | ERROR | 3248 | Si existe más de un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y con el mismo valor del tag cbc:PaymentMeansID (se repite) * Validación a partir del 01/01/2022 es ERROR | El tipo de transaccion o el identificador de la cuota no debe repetirse en el comprobante |
|  | ERROR | 3249 | Si el 'Indicador' es 'FormaPago', el valor del tag es 'Credito', el 'Tipo de Documento del adquiriente o usuario' es igual a RUC (6) y no existe al menos una cuota (no existe al menos un tag cac:PaymentTerms con cbc:ID con valor 'FormaPago' y cbc:PaymentMeansID con formato Cuota[0-9]{3} * Validación a partir del 01/01/2022 es ERROR | Si el tipo de transaccion es al Credito debe existir al menos información de una cuota de pago |
| `cac:PaymentTerms/cbc:Amount (Monto neto pendiente de pago)` | ERROR | 3250 | El formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales * Validación a partir del 01/01/2022 es ERROR | El Monto neto pendiente de pago no cumple el formato definido |
|  | ERROR | 3251 | Si existe un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y con 'Forma de pago' igual a 'Credito', el 'Tipo de Documento del adquiriente o usuario' es igual a RUC (6) y no existe el tag UBL * Validación a partir del 01/01/2022 es ERROR | Si el tipo de transaccion es al Credito debe consignarse el Monto neto pendiente de pago |
|  | ERROR | 3265 | Si existe un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y con 'Forma de pago' igual a 'Credito' y el valor del tag UBL es mayor al 'Importe total de la venta, cesión en uso o del servicio prestado' (/Invoice/cac:LegalMonetaryTotal/cbc:PayableAmount) * Validación a partir del 01/01/2022 es ERROR | El Monto neto pendiente de pago debe ser menor o igual al Importe total del comprobante |
|  | ERROR | 3319 | Si existe un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y con 'Forma de pago' igual a 'Credito' el 'Tipo de Documento del adquiriente o usuario' es igual a RUC (6) y el valor del tag UBL es diferente de la sumatoria del 'Monto de pago unico o de las cuotas'. * Validación a partir del 01/01/2022 es ERROR | La suma de las cuotas debe ser igual al Monto neto pendiente de pago. |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor del atributo es diferente al ingresado en 'Tipo de moneda' * Validación a partir del 01/09/2021 es ERROR | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |

## 176 177. Monto del pago único o de las cuotas Fecha del pago único o de las cuotas

- Nivel: Global · Condición: **C** · Tipo: `an9` · Formato/valor: "FormaPago"
- Etiqueta: `/Invoice/cac:PaymentTerms/cbc:ID (Indicador)`

| Etiqueta / atributo | Retorno | Código | Se devuelve cuando… | Mensaje |
|---|---|---|---|---|
|  | ERROR | 3244 | No existe al menos un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' * Validación a partir del 01/01/2022 es ERROR | Debe consignar la informacion del tipo de transaccion del comprobante |
| `cac:PaymentTerms/cbc:PaymentMeansID (Identificador de la cuota)` | ERROR | 3245 | Si el 'Indicador' es 'FormaPago' y no existe el tag UBL * Validación a partir del 01/01/2022 es ERROR | Debe informar si el tipo de transaccion es al Contado o al Credito |
|  | ERROR | 3246 | Si el 'Indicador' es 'FormaPago', el valor del tag es diferente de: - Contado - Credito - Cuota[0-9]{3} * Validación a partir del 01/01/2022 es ERROR | El tipo de transaccion o el identificador de la cuota no cumple con el formato esperado |
|  | ERROR | 3248 | Si existe más de un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y con el mismo valor del tag cbc:PaymentMeansID (se repite) * Validación a partir del 01/01/2022 es ERROR | El tipo de transaccion o el identificador de la cuota no debe repetirse en el comprobante |
|  | ERROR | 3252 | Si existe un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y con valor del tag con formato: Cuota[0-9]{3} y no existe un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y con valor del tag igual a 'Credito' * Validación a partir del 01/01/2022 es ERROR | Si existe información de cuota de pago, el tipo de transaccion debe ser al credito |
| `cac:PaymentTerms/cbc:Amount (Monto del pago único o de las cuotas)` | ERROR | 3253 | Si el 'Indicador' es 'FormaPago', y el formato del Identificador de la cuota es: Cuota[0-9]{3} y si existe el tag, el formato del Tag UBL es diferente de decimal positivo de 12 enteros y hasta 2 decimales * Validación a partir del 01/01/2022 es ERROR | El Monto del pago único o de las cuotas no cumple el formato definido |
|  | ERROR | 3254 | Si existe un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y el formato del 'Identificador de la cuota' es: Cuota[0-9]{3}, el 'Tipo de Documento del adquiriente o usuario' es igual a RUC (6) y no existe el tag UBL * Validación a partir del 01/01/2022 es ERROR | Si se consigna información de la cuota de pago, debe indicarse el monto de la cuota |
|  | ERROR | 3266 | Si existe un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y el formato del 'Identificador de la cuota' es: Cuota[0-9]{3} y el valor del tag UBL es mayor al 'Importe total de la venta, cesión en uso o del servicio prestado' (/Invoice/cac:LegalMonetaryTotal/cbc:PayableAmount) * Validación a partir del 01/01/2022 es ERROR | El Monto del pago único o de las cuotas debe ser menor o igual al Importe total del comprobante |
| `@currencyID` | ERROR | 2071 | Si existe el atributo, el valor del atributo es diferente al ingresado en 'Tipo de moneda' * Validación a partir del 01/09/2021 es ERROR | La moneda debe ser la misma en todo el documento. Salvo las percepciones que sólo son en moneda nacional |
| `cac:PaymentTerms/cbc:PaymentDueDate (Fecha del pago único o de las cuotas)` | ERROR | 3255 | Si el 'Indicador' es 'FormaPago', y el formato del 'Identificador de la cuota' es: Cuota[0-9]{3} y si existe el tag, el formato es diferente de YYYY-MM-DD * Validación a partir del 01/01/2022 es ERROR | Fecha del pago único o de las cuotas no cumple el formato definido |
|  | ERROR | 3256 | Si existe un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y el formato del 'Identificador de la cuota' es: Cuota[0-9]{3}, el 'Tipo de Documento del adquiriente o usuario' es igual a RUC (6) y no existe el tag UBL * Validación a partir del 01/01/2022 es ERROR | Si se consigna información de la cuota de pago, debe indicarse la fecha del pago único o de las cuotas |
|  | ERROR | 3267 | Si existe un tag cac:PaymentTerms con cbc:ID igual a 'FormaPago' y el formato del 'Identificador de la cuota' es: Cuota[0-9]{3} y el valor del tag UBL es menor o igual a la 'Fecha de emisión' (/Invoice/cbc:IssueDate) * Validación a partir del 01/01/2022 es ERROR | Fecha del pago único o de las cuotas no puede ser anterior o igual a la fecha de emisión del comprobante |
