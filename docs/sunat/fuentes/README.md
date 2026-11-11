# Documentos oficiales de SUNAT (fuentes)

Descargados de <https://cpe.sunat.gob.pe/guias-y-manuales> el 11 nov 2026. Se guardan aquí para saber
contra qué versión se construyó el sistema. **No editar.**

| Archivo | Uso |
|---|---|
| `Reglas de validacion - actualizado al 26.08.2026.xlsx` | Campos, validaciones, códigos de retorno, catálogos (Anexo 8) y control de cambios |
| `Archivos XSD - 2.1 (28.02.2022).zip` | Esquemas UBL 2.1 (y 2.0 para resumen diario y baja) |
| `Archivos XSL - 2.1 (06.09.2022).zip` | Validaciones de SUNAT en XSLT |

No se guardan en el repo (se descargan de la misma página): el catálogo 25 (`CCNU_MOD_2.xlsm`, sus
datos ya están en `InvoiceSystemPE.Common/Catalogs/Data`), las guías en PDF y el manual del programador.

Cuando SUNAT publique una versión nueva: reemplazar el archivo, regenerar los catálogos
(`docs/CATALOGOS-SUNAT.md`) y revisar la hoja "Control de Cambios".
