# Catálogos SUNAT y cambios de validación

> Los catálogos viven en **tablas maestras** (`Catalog`, `SunatCatalogItem`, `SunatProduct`). Los archivos de
> `Common/Catalogs/Data` son solo los **datos semilla** con los que se cargan esas tablas la primera vez.
> Diseño y carga: `docs/MODELO-DATOS.md`, sección 10.

## De dónde salen

| Dato | Archivo oficial | Dónde queda en el código |
|---|---|---|
| Anexo N.° 8 (35 catálogos, 683 códigos) | **Reglas de validación - actualizado al 26.08.2026** (hoja `Catálogos`) | `InvoiceSystemPE.Common/Catalogs/Data/annex8.json` |
| Catálogo 25: código de producto SUNAT (UNSPSC v14, ~52 800 códigos de clase y producto) | **CCNU_MOD_2.xlsm** | `InvoiceSystemPE.Common/Catalogs/Data/catalog25.tsv.gz` |

Ambos se descargan de <https://cpe.sunat.gob.pe/guias-y-manuales> (el catálogo 25, desde la página
"Código de producto SUNAT"). El Excel de reglas de validación queda en `docs/sunat/fuentes/`; el del
catálogo 25 no se guarda (solo sus datos generados).

Los catálogos 02 (monedas), 03 (unidades de medida), 04 (países) y 13 (ubigeo) remiten a listas
externas (ISO, UN/ECE, INEI). De 02 y 03 hay una lista corta de uso habitual en `Codes.cs`.

## Cómo se usan

- **Catálogos:** inyectar `ISunatCatalogRepository` → `IsValidAsync(catalog, code, issueDate)`,
  `SearchAsync(...)`, `GetAsync("09")`. Lee de las tablas, con caché.
- **Código de producto:** inyectar `ISunatProductRepository` → `IsValidAsync(code)` y `SearchAsync("arroz")`
  (para el buscador del panel). Consulta la tabla `SunatProduct`.
- **Constantes** para la lógica: `DocumentType.Invoice`, `IgvAffectationType.Taxable`, `Tax.Igv`,
  `CreditNoteReason.TotalRefund`, etc. Una prueba verifica que cada constante exista en el catálogo oficial.
- Los datos viven solo en las tablas. Su carga inicial está en `database/seed/01-sunat-catalogs.sql` (Anexo 8) y
  `database/seed/02-sunat-products.sql` (catálogo 25); ver `database/README.md`.

## Actualizar cuando SUNAT publique una nueva versión

1. Revisar la hoja **Control de Cambios** del Excel de reglas de validación.
2. **Códigos nuevos:** agregarlos al script de semilla que corresponde (`01-sunat-catalogs.sql` o
   `02-sunat-products.sql`), con su vigencia si la tiene, y actualizar la línea `-- Fuente:` del script, y crear una
   migración que lo vuelva a ejecutar (`migrationBuilder.Sql(SeedScript.Read(...))`): solo inserta lo que falta.
3. **Cambios de descripción, bajas o vigencias:** se corrigen en la semilla y, para las bases que ya los tienen, con un
   `UPDATE` en una migración (para dar de baja: `Active = 0`, nunca borrar).
4. `dotnet test InvoiceSystemPE.sln`: las pruebas leen los scripts y verifican, entre otras cosas, que cada constante
   de `Common/Catalogs` exista en su catálogo.

## Cambios que entran el 01/01/2027 (hoja Control de Cambios)

SUNAT los tenía para el 01/08/2026 y los postergó. Afectan al MVP:

| Tema | Cambio | Qué hacemos |
|---|---|---|
| **Código de producto SUNAT** (factura, boleta, notas) | Sigue siendo **opcional**, pero si se envía y no es válido deja de ser observación (OBS-4332 / OBS-4337) y pasa a **rechazo (ERR-3496)**. Válido = 8 dígitos, existe en el catálogo 25 y está al menos a nivel de clase. | Validar con `ISunatProductRepository.IsValidAsync` antes de enviar; si el producto no tiene código, no se envía la etiqueta. |
| **Nota de crédito** | Solo puede modificar **un** documento (ERR-3261); si modifica una boleta, la observación 4028 pasa a error 3286; los montos de la nota no pueden superar los del documento modificado (ERR-3503). Cambia la descripción del motivo 03. | Validaciones de la Etapa 3. |
| **Nota de débito** | Nuevo motivo **13 – Penalidades**, solo para operaciones inafectas (ERR-3507); el 03 pasa a "Penalidades / otros conceptos". | Catálogo 10 con vigencia desde 2027. |
| **Resumen diario** | Las gratuitas se desagregan: el código 05 del catálogo 11 se reemplaza por 06–09; se informa la tasa del IGV, el IGV de las gratuitas y el nombre del adquiriente. | Etapa 3; catálogo 11 con vigencias. |

Ya vigentes desde el 01/08/2026: nueva descripción del tipo de operación 0101 (catálogo 51) y
actualización del catálogo 25.

Lo que **no** nos afecta: liquidaciones de compra (ahí el código de producto sí es obligatorio),
documentos autorizados (DAE), contratos de colaboración empresarial y recibos de servicios públicos.