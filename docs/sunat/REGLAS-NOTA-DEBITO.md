# Reglas SUNAT: Nota de débito electrónica

Fuente primaria: `fuentes/Reglas de validacion - actualizado al 26.08.2026.xlsx`, hoja
`NotaDebito2_0`, y `fuentes/Archivos XSD/2.1/maindoc/UBL-DebitNote-2.1.xsd`. Revisión:
13 nov 2026. Estas reglas se aplican al producto desde el 01/01/2027.

## Datos y estructura

- UBL `2.1` y `CustomizationID` `2.0`.
- La numeración cumple `serie-correlativo`, con serie electrónica `F` o `B` y correlativo de 1 a 8
  dígitos.
- `DiscrepancyResponse/ResponseCode` pertenece al catálogo 10. El sustento es obligatorio, no lleva
  saltos de línea y tiene de 1 a 500 caracteres.
- Se informa un único documento modificado mediante `BillingReference/InvoiceDocumentReference`.

## Reglas de negocio que debe aplicar el sistema

1. El documento modificado debe ser factura electrónica (01) o boleta electrónica (03), de la empresa
   activa y aceptado por SUNAT.
2. La fecha de emisión de la nota no puede ser anterior al documento modificado (ERR-2885, salvo las
   excepciones que SUNAT indique expresamente para motivo 03).
3. Solo se modifica un comprobante (ERR-3194).
4. El documento referenciado debe estar registrado y no puede estar anulado ni rechazado
   (ERR-2209, ERR-2207 y ERR-2208).
5. Desde el 01/01/2027, el motivo `13` (penalidades) solo es válido si la operación es inafecta
   (ERR-3507, cambio resumido en `docs/CATALOGOS-SUNAT.md`).

## Catálogo 10 usado por el sistema

`01` intereses por mora, `02` aumento en el valor, `03` penalidades u otros conceptos y `13`
penalidades (vigente desde 2027 y restringido a operaciones inafectas). El catálogo completo se consulta
en las tablas maestras.

## Alcance y verificación pendiente

La nota usa una serie activa del tipo 08 que cumpla el patrón SUNAT. La convención concreta de series y
la vía de envío de notas de boleta se validan en beta (G1), sin codificarlas como una suposición.