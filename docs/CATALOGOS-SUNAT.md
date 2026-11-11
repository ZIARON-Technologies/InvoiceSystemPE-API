# Catálogos SUNAT y cambios de validación

> Los catálogos viven en **tablas maestras** (`Catalogo`, `CatalogoItem`, `ProductoSunat`). Los archivos de
> `Common/Catalogs/Data` son solo los **datos semilla** con los que se cargan esas tablas la primera vez.
> Diseño y carga: `docs/MODELO-DATOS.md`, sección 10.

## De dónde salen

| Dato | Archivo oficial | Dónde queda en el código |
|---|---|---|
| Anexo N.° 8 (35 catálogos, 683 códigos) | **Reglas de validación - actualizado al 26.08.2026** (hoja `Catálogos`) | `InvoiceSystemPE.Common/Catalogs/Data/anexo8.json` |
| Catálogo 25: código de producto SUNAT (UNSPSC v14, ~52 800 códigos de clase y producto) | **CCNU_MOD_2.xlsm** | `InvoiceSystemPE.Common/Catalogs/Data/catalogo25.tsv.gz` |

Ambos se descargan de <https://cpe.sunat.gob.pe/guias-y-manuales> (el catálogo 25, desde la página
"Código de producto SUNAT"). El Excel de reglas de validación queda en `docs/sunat/fuentes/`; el del
catálogo 25 no se guarda (solo sus datos generados).

Los catálogos 02 (monedas), 03 (unidades de medida), 04 (países) y 13 (ubigeo) remiten a listas
externas (ISO, UN/ECE, INEI). De 02 y 03 hay una lista corta de uso habitual en `Codigos.cs`.

## Cómo se usan

- **Catálogos:** inyectar `ICatalogosSunat` → `EsValidoAsync(catalogo, codigo, fechaEmision)`,
  `BuscarAsync(...)`, `ObtenerAsync("09")`. Lee de las tablas, con caché.
- **Código de producto:** inyectar `IProductosSunat` → `EsValidoAsync(codigo)` y `BuscarAsync("arroz")`
  (para el buscador del panel). Consulta la tabla `ProductoSunat`.
- **Constantes** para la lógica: `TipoDocumento.Factura`, `TipoAfectacionIgv.Gravado`, `Tributo.Igv`,
  `MotivoNotaCredito.DevolucionTotal`, etc. Una prueba verifica que cada constante exista en el catálogo oficial.
- No usar directamente `CatalogosSunat` ni `CodigosProductoSunat` (clases de `Common`): son los datos
  semilla para la carga inicial y las pruebas.

## Actualizar cuando SUNAT publique una nueva versión

```bash
pip install openpyxl
python3 tools/catalogos/generar_catalogos.py "Reglas de validación - actualizado al DD.MM.AAAA.xlsx" \
  "SUNAT - Reglas de validación, actualizado al DD.MM.AAAA (hoja Catálogos, Anexo N.° 8)" "CCNU_MOD_2.xlsm"
dotnet test InvoiceSystemPE.sln
```

Revisar la hoja **Control de Cambios** del Excel y actualizar la tabla `VIGENCIAS` del script si hay
códigos con fecha de inicio o fin futura.

Eso actualiza los datos semilla. En una base de datos que ya existe, la carga inicial solo **agrega**
los códigos nuevos; los cambios de descripción, las bajas y las vigencias se aplican directamente en
las tablas (o con una migración de datos).

## Cambios que entran el 01/01/2027 (hoja Control de Cambios)

SUNAT los tenía para el 01/08/2026 y los postergó. Afectan al MVP:

| Tema | Cambio | Qué hacemos |
|---|---|---|
| **Código de producto SUNAT** (factura, boleta, notas) | Sigue siendo **opcional**, pero si se envía y no es válido deja de ser observación (OBS-4332 / OBS-4337) y pasa a **rechazo (ERR-3496)**. Válido = 8 dígitos, existe en el catálogo 25 y está al menos a nivel de clase. | Validar con `IProductosSunat.EsValidoAsync` antes de enviar; si el producto no tiene código, no se envía la etiqueta. |
| **Nota de crédito** | Solo puede modificar **un** documento (ERR-3261); si modifica una boleta, la observación 4028 pasa a error 3286; los montos de la nota no pueden superar los del documento modificado (ERR-3503). Cambia la descripción del motivo 03. | Validaciones de la Etapa 3. |
| **Nota de débito** | Nuevo motivo **13 – Penalidades**, solo para operaciones inafectas (ERR-3507); el 03 pasa a "Penalidades / otros conceptos". | Catálogo 10 con vigencia desde 2027. |
| **Resumen diario** | Las gratuitas se desagregan: el código 05 del catálogo 11 se reemplaza por 06–09; se informa la tasa del IGV, el IGV de las gratuitas y el nombre del adquiriente. | Etapa 3; catálogo 11 con vigencias. |

Ya vigentes desde el 01/08/2026: nueva descripción del tipo de operación 0101 (catálogo 51) y
actualización del catálogo 25.

Lo que **no** nos afecta: liquidaciones de compra (ahí el código de producto sí es obligatorio),
documentos autorizados (DAE), contratos de colaboración empresarial y recibos de servicios públicos.
