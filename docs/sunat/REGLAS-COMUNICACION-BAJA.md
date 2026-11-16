# Reglas SUNAT: Comunicación de baja

Fuente primaria: `fuentes/Reglas de validacion - actualizado al 26.08.2026.xlsx`, hoja
`Comunicación de Baja1_0`, y `fuentes/Archivos XSD/2.0/maindoc/UBLPE-VoidedDocuments-1.0.xsd`.
Revisión: 13 nov 2026.

- El documento usa UBL `2.0` y `CustomizationID` `1.0`.
- Su identificador es `RA-YYYYMMDD-N`, único por empresa y fecha de generación; debe coincidir con el
  nombre del archivo (ERR-2220 y ERR-2324).
- `IssueDate` no puede ser posterior al envío (ERR-2301). `ReferenceDate` es la fecha de emisión de
  los documentos dados de baja y no puede ser posterior a `IssueDate` (ERR-2671).
- Cada línea identifica el comprobante, su tipo, serie, correlativo y un motivo no vacío. Esta etapa
  admite facturas y notas aceptadas; las boletas se anulan mediante resumen diario.
- El envío se hace con `sendSummary`; SUNAT responde un ticket que el Worker consulta con `getStatus`.

El plazo exacto de presentación para 2027 sigue anotado como G2 hasta contrastarlo con la norma vigente
y una prueba beta.