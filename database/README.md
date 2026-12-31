# Base de datos: datos iniciales

El esquema lo crea la migración `InitialModel`. Los **datos de referencia** no están en el código: viven en las tablas
y los carga la migración `ReferenceData`, que ejecuta los scripts de `seed/` en orden. Con
`dotnet ef database update` (o con el paquete de migraciones en Azure) se crea el esquema y se cargan los datos en un
solo paso; no hay que ejecutar nada aparte.

## Scripts de semilla (`seed/`)

| Script | Tablas | Contenido |
|---|---|---|
| `01-sunat-catalogs.sql` | `Catalog.SunatCatalog`, `Catalog.SunatCatalogItem` | 35 catálogos del Anexo 8, 683 códigos |
| `02-sunat-products.sql` | `Catalog.SunatProduct` | 52 840 códigos del catálogo 25 |
| `03-ubigeo.sql` | `Catalog.Ubigeo` | 1 893 distritos del INEI |
| `04-sunat-response-codes.sql` | `Catalog.SunatResponseCode` | 2 077 códigos de retorno |
| `05-localization.sql` | `Localization.Language`, `Localization.TextEntry`, `Localization.TextTranslation` | es-PE y en-US: mensajes de la API y los correos, nombres de permisos y perfiles |
| `06-security.sql` | `Security.PermissionGroup`, `Security.Permission`, `Security.RoleTemplate`, `Security.RoleTemplatePermission` | Permisos de empresa y perfiles predefinidos de cada cuenta nueva |
| `07-subscription-plans.sql` | `Platform.SubscriptionPlan`, `Platform.PlanBenefit`, `Platform.PlanTranslation`, `Platform.PlanTranslationBenefit` | Planes `TRIAL`, `BASIC`, `PRO` y `MULTI` con sus beneficios, en español y en inglés |

- Son **idempotentes**: cada `INSERT` lleva `WHERE NOT EXISTS`, así que solo agregan lo que falta y nunca pisan lo
  que se editó en las tablas.
- Van embebidos en `InvoiceSystemPE.Infrastructure` (`DataAccess/EFCore/Seed/SeedScript.cs` los lee) y corren dentro
  de la transacción de la migración.
- Los literales llevan prefijo `N'…'` solo para que los acentos lleguen intactos a las columnas `varchar` con
  intercalación UTF-8, sea cual sea la intercalación por defecto de la base.

## Cómo se mantienen

- **Datos nuevos** (códigos que publica SUNAT, un permiso, un perfil predefinido, un plan): se agregan sus filas al
  script que corresponde y se crea una migración nueva que lo vuelva a ejecutar
  (`migrationBuilder.Sql(SeedScript.Read("06-security.sql"))`). Como el script solo inserta lo que falta, en las bases
  existentes agrega lo nuevo y en las nuevas carga todo.
- **Mensaje nuevo en la API o en los correos** (`AppResponseMessages`): agregar su clave en `TextEntry` y sus dos
  traducciones (es-PE idéntica al texto del código, y en-US) en `05-localization.sql`, y la migración que lo ejecute.
  La prueba `Every_code_message_is_in_the_seed_in_both_languages` falla si falta alguna.
- **Permiso nuevo:** constante en `Common/Security/Permissions.cs`, fila en `06-security.sql` y sus textos
  `Permission.<código>.Name` y `.Description` en `05-localization.sql`. La prueba
  `The_seed_permissions_match_the_code_and_the_templates_use_them` compara el código con la semilla.
- **Un dato cambia** (descripción, vigencia, texto): se corrige en la semilla y, para las bases que ya lo tienen, con un
  `UPDATE` en una migración.
- Las pruebas leen estos mismos scripts (`InvoiceSystemPE.UnitTests/Seed`), y `CatalogTablesSqlTests` aplica las
  migraciones contra SQL Server LocalDB y vuelve a ejecutar los scripts (prueba explícita).
