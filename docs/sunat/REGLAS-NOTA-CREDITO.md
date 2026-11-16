# Reglas SUNAT: Nota de crédito electrónica

Fuente primaria: `fuentes/Reglas de validacion - actualizado al 26.08.2026.xlsx`, hoja
`NotaCredito2_0`, y `fuentes/Archivos XSD/2.1/maindoc/UBL-CreditNote-2.1.xsd`. Revisión:
13 nov 2026. Estas reglas se aplican al producto desde el 01/01/2027.

## Datos y estructura

- UBL `2.1` y `CustomizationID` `2.0`.
- El identificador tiene el formato `serie-correlativo`; para documentos electrónicos la serie es
  `F` o `B` seguida de tres caracteres alfanuméricos y el correlativo tiene de 1 a 8 dígitos.
- `DiscrepancyResponse/ResponseCode` es obligatorio y pertenece al catálogo 09; su descripción es
  obligatoria, sin saltos de línea, y tiene de 1 a 500 caracteres.
- Se referencia exactamente un documento con `BillingReference/InvoiceDocumentReference`: serie,
  correlativo y tipo. Para esta primera versión se admiten solamente factura electrónica (01) y
  boleta electrónica (03) ya emitidas por la misma empresa.

## Reglas de negocio que debe aplicar el sistema

1. El documento modificado debe existir, pertenecer a la empresa activa y estar aceptado por SUNAT.
2. La fecha de la nota no puede ser anterior a la fecha del documento modificado (ERR-2885).
3. Una nota modifica un único comprobante (ERR-3261 desde el cambio aplicable el 01/01/2027).
4. Salvo el motivo 10, el documento referenciado debe estar registrado y no estar anulado ni rechazado
   (ERR-2119, ERR-2120 y ERR-2121).
5. El total y cada componente gravado, exonerado, inafecto, gratuito, exportación e impuesto no pueden
   superar los del documento referido; el servicio no debe depender de la tolerancia de SUNAT
   (ERR-3286 y ERR-3503).
6. La moneda y los datos del cliente se copian del documento modificado para preservar la trazabilidad.

## Catálogo 09 usado por el sistema

`01` anulación de la operación, `02` anulación por error en RUC, `03` corrección por error en la
descripción, `04` descuento global, `05` descuento por ítem, `06` devolución total, `07` devolución
por ítem, `08` bonificación, `09` disminución en el valor y `10` otros conceptos. El catálogo completo
queda administrado en las tablas maestras; las constantes solo evitan códigos mágicos en la lógica.

## Alcance y verificación pendiente

La serie de la nota se valida con el formato oficial y se selecciona mediante las series activas de la
empresa. La correspondencia operativa entre la serie de la nota y la del documento origen se verifica en
beta (G1); no se debe codificar una convención como `FC01` sin esa prueba.