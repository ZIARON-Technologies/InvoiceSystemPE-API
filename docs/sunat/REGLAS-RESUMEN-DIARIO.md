# Reglas SUNAT: Resumen diario

Fuente primaria: `fuentes/Reglas de validacion - actualizado al 26.08.2026.xlsx`, hoja
`Resumen Diario1_1`, y `fuentes/Archivos XSD/2.0/maindoc/UBLPE-SummaryDocuments-1.1.xsd`.
Revisión: 13 nov 2026.

- El documento usa UBL `2.0` y `CustomizationID` `1.1`.
- Su identificador es `RC-YYYYMMDD-N`, único por empresa y fecha de generación. Debe coincidir con el
  nombre del archivo (ERR-2220, ERR-2223).
- `IssueDate` es la fecha de generación y no puede ser futura (ERR-2236); `ReferenceDate` corresponde
  a la fecha de emisión de los comprobantes incluidos.
- Cada línea contiene el tipo, serie, correlativo, estado del catálogo 19 y los importes/tributos que
  exige el XSD. Para la anulación se emplea estado `3`.
- En esta etapa el resumen se crea por solicitud de anulación y se agrupa por empresa y fecha de emisión
  de boletas (03) aceptadas. No se usa como sustituto silencioso de un `sendBill` fallido (G6).
- SUNAT responde un ticket; el Worker debe consultar `getStatus` hasta obtener aceptación o rechazo.

El plazo exacto aplicable desde 2027 sigue abierto como G2 y no se inferirá de la fecha actual.