# InvoiceSystemPE-API — contexto para trabajar

Backend de facturación electrónica SUNAT (Perú). **Plan, glosario, alcance del MVP y
cronograma por etapas:** `ziaron-foundation/03-products/invoice-system/PLAN-FACTURACION.md` (leer primero).
Frontend: repo `InvoiceSystemPE-UI` (Angular). Las capas y carpetas de solución siguen el esquema de
`LiquidacionPeajesNewBackend`, pero **no se copian sus convenciones**: es un proyecto nuevo y se trabaja
con las prácticas actuales de .NET (sin prefijos ni sufijos heredados). Excepción pedida por el usuario:
`Program.cs` de WebAPI y Worker se mantiene como clase `Program` con `public static async Task Main`, igual
que en peajes (no usar instrucciones de nivel superior).

## Estado

Etapas 0 a 8 cerradas en código (rama `feature/etapa-8`): modelo y catálogos SUNAT en tablas maestras; emisión de
factura, boleta, notas, baja y resumen diario con firma, envío, CDR, reintentos y PDF (`docs/EMISION-SUNAT.md`);
productos, suscripciones, credenciales de producción y API pública v1; panel, reportes y configuración guiada;
correo con plantillas, MFA, reautenticación y auditoría de seguridad; enlaces compartibles; GRE remitente y
transportista (`docs/GUIAS-REMISION.md`), webhooks, descarga masiva, SIRE y operaciones de la factura; suscripciones y
cobros con pasarelas apagadas y panel de plataforma (`docs/COBROS.md`). Lo que falta es validación externa (SUNAT beta,
proveedores de pago, correo y SMS, Azure) y pruebas integrales, en la etapa final.

**Pendientes y dudas por confirmar: `docs/PENDIENTES.md`** (leer siempre; mantenerlo al día: cada duda
o hallazgo nuevo se anota ahí, y lo que se confirme se marca con su fuente).

- El producto saldrá en 2027: trabajar siempre con las reglas vigentes desde el 01/01/2027.
- Se trabaja sobre la copia local del usuario (`D:\GIT\ZIARON Technologies`); él compila, prueba y hace push.
- **No abrir PR hacia `main` por ahora:** no se integra nada a `main` hasta que el frontend esté activo y
  estable para probar lo implementado. Las etapas se integran solo en `develop`.
- **No hacer commit por cuenta propia.** Los cambios se dejan en el working tree o en el stage para que el
  usuario los revise en Visual Studio (Git Changes). El commit, el push y los pull requests se hacen solo
  cuando él lo confirma. Al terminar, listar qué archivos se crearon y cuáles se modificaron.
- Archivos `.cs`: sin línea vacía al final, y con los `using` separados por grupos (System primero).
- Nullable está deshabilitado en todos los proyectos: no usar el operador `!` (`null!`, `value!.X`), que solo genera el
  mensaje S8970.
- Observabilidad: `SystemTelemetry` para actividades y métricas propias; exportación con `ExportableTelemetryAdd`
  (sección `OpenTelemetry`, apagada por defecto). Nunca agregar a una traza cuerpos, cabeceras, texto SQL, tokens ni datos
  de tarjeta.

Qué va en cada documento: `README.md` describe el proyecto (arquitectura, cómo levantarlo, estado);
este archivo, las reglas y convenciones para desarrollar; `docs/PENDIENTES.md`, lo pendiente y lo dudoso.

**Antes de programar, leer las reglas:** las globales de ZIARON (`ziaron-foundation/07-engineering`: generales, .NET y
SQL, peer review y flujo de Git) y las propias de este producto en `docs/REGLAS-DESARROLLO.md`. Con ellas el peer review
automático revisa cada pull request; todo cambio debe cumplirlas para poder integrarse.

## Comandos

```bash
dotnet build InvoiceSystemPE.sln
dotnet test InvoiceSystemPE.sln
dotnet run --project InvoiceSystemPE.WebAPI   # /swagger (Development), /api/health, /api/health/ready
dotnet run --project InvoiceSystemPE.Worker
```

## Estructura

Proyectos en la raíz (como en peajes) y agrupados en **carpetas de solución**:
`1. Domain Layer` (Domain, Common) · `2. Infrastructure Layer` (Infrastructure, Sunat,
Documents) · `3. Application Layer` (Application) · `4. Presentation Layer` (WebAPI,
Worker) · `5. Tests` (UnitTests, IntegrationTests). Formato `.sln` clásico (no `.slnx`).

### Reglas de dependencia (las verifican las pruebas de `UnitTests/Architecture`)

- `Common` no depende de nada. `Domain` solo de `Common`.
- `Application` depende de `Domain` y `Common`; NUNCA de Infrastructure/Sunat/Documents/WebAPI/Worker
  (usa interfaces definidas en Domain/Application que implementan las capas externas).
- `Infrastructure`, `Sunat` y `Documents` dependen de `Domain` y `Common`.
- `WebAPI` y `Worker` son los únicos que conocen todas las capas (composición).

### Convenciones

- Cada capa expone `ServiceCollection/DependencyInjection.cs` con un método
  `AddXxxServices()`; `Program.cs` de WebAPI y Worker los encadena.
- Cada capa tiene `AssemblyReference` (escaneo por ensamblado y pruebas de arquitectura).
- Cada `.csproj` lleva su configuración completa (decisión de Wilmer, 2 dic 2026: sin `Directory.Build.props`,
  `global.json`, `.editorconfig` ni `dotnet-tools.json`): `TargetFramework`, `Nullable` (disable), `ImplicitUsings` y la
  **firma de la empresa** (Product, Company, Authors, Copyright, Version). Los proyectos y namespaces NO llevan el nombre
  de la empresa a propósito; si cambia, se edita la firma en cada `.csproj` (la usan las plantillas de correo).
- JSON de la API en camelCase (estándar para APIs públicas; en peajes se usa
  `PropertyNamingPolicy = null`).
- Errores no controlados → `ExceptionMiddleware` responde `ProblemDetails` con `traceId`
  (sin detalles internos).
- Pruebas con NUnit (como en peajes).
- Todo el código en inglés (decisión 28): clases, métodos, variables, archivos, carpetas, rutas, JSON y claves de
  configuración; los nombres de SUNAT, Culqi, Izipay y Decolecta no se tocan. Entidades **sin sufijo** (`Document`,
  `Company`; base `AuditableEntity`); tablas en singular y PascalCase dentro de su esquema (`Billing`, `Catalog`,
  `Security`, `Platform`, `Integration`, `Audit`; nunca `dbo`), sin prefijos de tabla (`TB_` no) y con prefijo en
  restricciones e índices (`PK_`, `FK_`, `IX_`, `UX_`, `CK_`). Texto en `varchar` con intercalación UTF-8. Claves **identity** (`smallint`/`int`/`bigint`)
  y `PublicId` (Guid) en lo que expone la API: la API nunca muestra el `Id` interno.
- Toda entidad de una empresa implementa `ICompanyOwned`; `AppDbContext` le aplica el filtro por
  empresa (`ICurrentCompany`). Sin empresa activa, las consultas no devuelven nada.
- Los códigos de catálogo SUNAT se guardan tal cual (`"01"`, `"PEN"`, `"10"`). Los catálogos viven en
  **tablas maestras** (`Catalog`, `SunatCatalogItem`, `SunatProduct`): consultarlos SIEMPRE con
  `ISunatCatalogRepository` / `ISunatProductRepository`. En código solo quedan las constantes de los códigos de los
  que depende la lógica (`Common/Catalogs`: `DocumentType`, `Tax`, `IgvAffectationType`…); no escribir códigos sueltos.
- **Datos de referencia fuera del código (decisión 31):** catálogos, productos, ubigeo, códigos de retorno, idiomas y
  textos, permisos y perfiles predefinidos y planes se cargan con los scripts idempotentes de `database/seed`, que ejecuta
  la migración `ReferenceData` (ver `database/README.md`); datos nuevos ⇒ filas en el script y una migración que lo
  vuelva a ejecutar. Nada de listas, archivos embebidos ni inicializadores con datos en el
  código. Un mensaje nuevo en `AppResponseMessages` lleva su fila es-PE y en-US en `05-localization.sql`.
- **Documentación:** cada tipo y miembro lleva su propio `/// <summary>` (con `<param>` y `<returns>`), también los que
  implementan una interfaz: nunca `/// <inheritdoc />`. Todos los `.csproj` generan el archivo de documentación, así que
  el compilador avisa si falta (CS1591).
- **Analizadores:** sin advertencias ni mensajes de Visual Studio (IDE, CA, Sonar, NUnit); se aplica lo que piden,
  incluidas las expresiones de colección `[.. ]` cuando IDE0305/IDE0028 las sugieren.
- **Un tipo por archivo**, con el nombre del tipo. `Domain/Interfaces` solo tiene contratos (`I*`); los registros que
  usan esos contratos van en `Domain/Models` y las excepciones en `Domain/Exceptions`. Las clases de prueba terminan
  en `Tests`; los dobles de prueba van en `UnitTests/TestDoubles`.
- **Tipos de datos (pedido del usuario):** texto siempre `varchar`/`char` (convención `AreUnicode(false)` en
  `AppDbContext`); nunca `nvarchar`, `text`, `ntext`, `image`, `datetime` ni `money`. Fechas `datetime2`/`date`,
  importes `decimal`. Ver D11 en `docs/MODELO-DATOS.md`.
- Cambio en una entidad ⇒ nueva migración (`dotnet ef migrations add`, ver `docs/MODELO-DATOS.md`).
  Una sola migración por rama y, si se aplica en la base de dev compartida, con el turno de migración
  (`ziaron-foundation/07-engineering/FLUJO-GIT.md`, sección "Migraciones de base de datos").
- Cadena de conexión: `ConnectionStrings:Default` por user-secrets / variable de entorno. Igual `Jwt:Password`.
- Sesión: el token de acceso (JWT, 15 min) solo lleva `PublicId` de usuario y empresa y el id de la sesión
  (claims en `SessionClaims`); `CurrentCompanyMiddleware` fija la empresa activa a partir de él. El token de refresco
  va en la cookie HttpOnly `isp_session` y en la base solo su hash.
- **Sesión única** (`Session:UniqueSession`): al iniciar sesión se revocan las demás (`RevocationReason.OtherSession`) y
  `ActiveSessionMiddleware` rechaza (401 `session-replaced`) los tokens de una sesión cerrada. Toda revocación de un
  token lleva su motivo: solo el reuso de uno **renovado** se toma como robo. Con varias empresas, el inicio de sesión
  empieza sin empresa (el frontend pide elegir).
- **Empresa de la pantalla:** si llega la cabecera `X-Company` y no es la del token, `CurrentCompanyMiddleware`
  responde 409 `company-changed` (cambió de empresa en otra pestaña) y no ejecuta nada.
- **Autorización por defecto:** la API tiene `FallbackPolicy` (todo endpoint exige token). Un endpoint público se
  marca con `[AllowAnonymous]` a propósito. Límites de peticiones en la sección `RateLimit` (`RateLimitOptions`):
  global por usuario o IP, `AuthenticationLimit` y `IssuanceLimit`.
- **Permisos:** códigos en `Common/Security/Permissions.cs` (también la lista de perfiles predefinidos). Viajan en
  el token (claim `permission`) y cada endpoint de una empresa lleva `[RequiresPermission(Permissions.X)]`, que además
  exige empresa activa. Permiso nuevo ⇒ constante, módulo y, si aplica, perfiles predefinidos (y migración de
  datos para las cuentas existentes).
- **Interfaces (contratos):** todo lo que se registra en la inyección de dependencias se expone por una interfaz
  (`AddScoped<IXxx, Xxx>()`), en su propio archivo (`IXxx.cs`), y quien lo usa (controlador, middleware, job, otro
  servicio o prueba que lo pide al contenedor) recibe la interfaz, nunca la clase. La interfaz y la clase llevan cada
  una su `/// <summary>` completo (no se reemplaza por `inheritdoc` en las clases nuevas). Los repositorios y
  proveedores externos se definen en Domain/Application y los implementa Infrastructure. Si una clase cumple dos
  contratos con una sola instancia (p. ej. `CurrentCompany`, `TechnicalEventQueue`), se registra la clase una vez y
  cada interfaz apunta a ella. Sin interfaz propia solo quedan las opciones de configuración (`OpcionesXxx`), los
  `BackgroundService`, los middleware y el interceptor de EF Core, porque el framework ya define su contrato.
- **Casos de uso** en `Application/<Modulo>/<Modulo>Service.cs` con su interfaz; devuelven `ApiResponse<T>`
  (`Application/Shared`) y los controladores heredan de `ApiController`, que lo traduce a 400/403/404/409 con
  `ProblemDetails`. Mensajes de error en lenguaje claro para el usuario final; errores de campo en camelCase.
- Datos de una empresa: siempre de la **empresa activa** (`ApiController.CurrentCompany`), nunca un `companyId`
  recibido del cliente.
- **Emisión:** el número de la serie se toma con `IDocumentSeriesRepository.TakeNumberNextAsync` dentro de la
  transacción de `IDocumentRepository.StartTransactionAsync` y **después** de validar (sin saltos ni
  duplicados). Todo envío a SUNAT pasa por `IDocumentSubmitter` (control de concurrencia con `RowVersion`: la API y
  el Worker nunca envían lo mismo dos veces). Fechas: `IssueDate` en hora de Perú (`PeruTime`); `SubmissionDate`,
  `ResponseDate` y `NextAttemptAt` en UTC.
- **SUNAT:** códigos de retorno solo con `SunatResponseCodes` (traduce a mensajes claros y clasifica: aceptado,
  rechazado, no recibido o error temporal). Las descripciones oficiales están en la tabla `Catalog.SunatResponseCode`
  (`ISunatResponseCodeRepository`), cargada con `database/seed/04-sunat-response-codes.sql`.
- **Credenciales SUNAT** solo con `ISunatCredentials`: las que la empresa registra en "Certificado digital" (en beta
  también; si no las registró, el respaldo `Sunat:Beta` de user-secrets y un certificado autofirmado). Los secretos
  (clave SOL, .pfx y su contraseña) solo con `ISecretStore`: por defecto la tabla `Secret`, **cifrados con Data
  Protection** (llaves fuera de la base); `Secrets:Store = KeyVault` para Key Vault. Nunca legibles en la base ni en
  el repo. Archivos (XML y CDR) solo con `IFileStorage`.
- **Operaciones de la factura:** importes con `TaxOperations` (`Domain/Calculation`) y reglas en
  `DocumentValidator.Operations.cs`; anticipos con `DocumentPrepayment` (un anticipo se descuenta una sola vez) y
  cuotas hasta el **neto pendiente** (total − detracción − retención). Códigos solo con las constantes de `Codes.cs`
  (`OperationType`, `DiscountCharge`, `RelatedDocumentType`).
- **GRE:** reglas en `DespatchAdviceRules` (las replica `despatch-advice.model.ts` de la UI) y contrato en
  `docs/GUIAS-REMISION.md`. Los errores de listas van como `items[0].quantity`.
- **Correos:** solo con `IEmailService.SendAsync(EmailMessage)`. Correo nuevo = un `record` en `Domain/Email` y
  su plantilla (`Infrastructure/Email/Templates/<name>.html` y `.txt`, dentro de `base`), registrado en
  `EmailTemplateRenderer`. Nunca HTML armado en la lógica ni remitentes, URLs o claves en el código (sección `Email`). El
  medio es `IEmailSender` (`Disabled`, `LocalFolder` en Development; el proveedor real va en la Etapa 7).
- **Acciones críticas** (perfiles, accesos, API keys, credenciales SUNAT y lo que se agregue de ese nivel) llevan
  `[RequiresReauthentication]`. Los eventos de seguridad de
  la cuenta pasan por `ISecurityNotifier` (auditoría + aviso por correo) con acciones de `AuditActions`; nunca se
  guardan secretos ni códigos en la auditoría.
- **Quitar un acceso** es baja lógica (`CompanyUser.VoidedAt`): toda consulta de accesos filtra `VoidedAt == null`.
- **Seguridad transversal** (`docs/SEGURIDAD.md`): las cabeceras las pone `SecurityHeaderMiddleware`; no
  quitarlas por endpoint. Toda URL que venga de un usuario se valida con `NetworkAddresses.IsPublicHost` y se llama con
  un `HttpClient` que use `WebhookSender.CreateHandler` (IP pública al conectar, sin redirecciones). Endpoints que lean
  la cookie de sesión llevan `[TrustedOrigin]`. El límite global de cuerpo es 1 MB: un endpoint que reciba más sube el
  suyo con `[RequestSizeLimit]`. IP del cliente detrás de un proxy solo con la sección `ProxyInverso`; llaves de Data
  Protection con `AddDataProtectionKeys` (sección `DataProtection`).
- WebAPI y Application generan su archivo de documentación XML: los comentarios `///` de controladores y modelos
  salen en Swagger. Documentar cada endpoint, caso de uso y modelo público.

### Estilo de código (acordado con Wilmer, 2 dic 2026)

Sin `.editorconfig`: Visual Studio usa sus reglas por defecto y SonarLint las suyas. Para verlas todas sin abrir cada
archivo: Opciones → C# → Avanzado → análisis en segundo plano: "Toda la solución". Meta: **0 advertencias y 0 mensajes**.

| Elemento | Estilo | Ejemplo |
|---|---|---|
| Clases, records, interfaces (`I`), enums, métodos, propiedades, eventos | PascalCase | `CreateAsync`, `LegalName`, `IWebhookSender` |
| Constantes (`const`) y campos `static readonly` | PascalCase (no MAYÚSCULAS) | `MaxPassword`, `JsonOptions` |
| Variables locales, parámetros y elementos de tuplas desarmadas | camelCase | `total`, `var (items, total) = ...` |
| Campos privados de instancia | `_camelCase` | `_protector` |
| Records posicionales: propiedades generadas | PascalCase | `record CompanyDetail(string LegalName)` |
| Propiedades JSON de la API | camelCase | `legalName`, `publicId` |

Además:

- Los nombres de records posicionales representan propiedades públicas y usan PascalCase, aunque aparezcan entre paréntesis. En los demás parámetros de métodos y constructores se usa camelCase.
- Respetar los nombres exigidos por SUNAT y otros proveedores (JSON, XML, SOAP y cabeceras). Al normalizar C#, conservar el nombre serializado mediante el atributo o mapeo adecuado y no cambiar contratos existentes sin revisar frontend e integradores.
- Un método o constructor con más de siete parámetros merece revisión; cinco o seis también si dificultan su uso. No es un límite del lenguaje. Agrupar en un tipo con significado cuando los datos pertenezcan al mismo concepto; no agrupar artificialmente dependencias ni cambiar firmas públicas sin analizar compatibilidad. Considerar el token de cancelación y los parámetros del framework al valorar el caso.
- Documentar con `/// <summary>` los métodos y propiedades cuando ayude a entender su propósito; en contratos públicos documentar parámetros y retornos cuando aporten información. La clase lleva su propio `/// <summary>` aunque implemente una interfaz (no se reemplaza por `inheritdoc`); evitar comentarios genéricos o que solo repitan el nombre. El código generado se mantiene al margen.

- `namespace X;` de archivo (sin llaves). `sealed` en clases que no se heredan y `record` para datos de entrada y salida.
- **Listas:** como pide Visual Studio (IDE0305), una consulta LINQ se materializa con la expresión de colección
  `[.. query]` (equivale a `.ToList()` / `.ToArray()` según el tipo de destino; `..` = "todos los elementos de").
  Regla para decidir: si el destino tiene **tipo declarado** (lo que devuelve el método, una propiedad, un parámetro o
  una variable con tipo), `[.. query]`; si es **`var`**, `.ToList()`, porque `[..]` necesita saber qué tipo crear.
  `.ToHashSet()` y `.ToDictionary()` se mantienen. Listas literales cortas: `["a", "b"]` o `[]`. Para comprobarlo:
  `dotnet format style InvoiceSystemPE.sln --verify-no-changes --diagnostics IDE0305 --severity info` (sin avisos).
- **Sin operador `!` (null-forgiving):** los proyectos tienen `<Nullable>disable</Nullable>`, así que `x!.Value` no
  aporta nada y Sonar lo marca (S8970). Usar `x.Value`, `x?.Value` o validar el nulo antes.
- **Validaciones con `if` y llaves** (guard clauses: `if (...) { return ...; }` y luego el caso normal). El ternario solo
  para elecciones simples de una línea; nunca encadenado ni con `throw` dentro.
- Constructores primarios cuando la clase solo guarda dependencias (`public sealed class X(IRepo repo)`).
- Logs con valores calculados dentro de `if (logger.IsEnabled(LogLevel.Information))`; `JsonSerializerOptions` en un campo
  `static readonly`, nunca creado en cada llamada.
- Pruebas: dos o más `Assert` seguidos van SIEMPRE dentro de `using (Assert.EnterMultipleScope()) { ... }` (evita el
  mensaje NUnit2045), también después de leer un dato de la base; arreglos esperados en campos
  `static readonly` con nombre claro (`PayerErrors`); dependencias entre pruebas con `[DependsOnTest]` (no `Order`).
- DTO de un servicio externo: propiedades en PascalCase con `[JsonPropertyName("nombre_externo")]`.
- Las migraciones (`Migrations/*.cs`) son código generado: no se analizan ni se editan a mano.
- Sin archivos de supresión globales: una regla que no aplique se apaga en el propio código, en el lugar puntual, con
  `[SuppressMessage(..., Justification = "...")]` o `#pragma warning disable` y su motivo.

## Flujo de ramas

Según `ziaron-foundation/07-engineering/FLUJO-GIT.md`: `feature/*`, `fix/*`, `refactor/*`… salen de `develop`;
`hotfix/*` sale de `main` y vuelve a `main` y `develop`; título del PR con su tipo (`feat:`, `fix:`…). `main` y
`develop` protegidas (solo por PR). El CI (`.github/workflows/ci.yml`) compila y prueba cada PR.

## Seguridad (obligatorio)

- **Nunca** subir secretos al repo: cadenas de conexión con contraseña, claves JWT,
  certificados `.pfx`, usuarios/claves SOL, API keys. En local: `dotnet user-secrets`;
  en Azure: Key Vault / variables de entorno. `appsettings.json` solo con valores no sensibles.
- Certificados y claves SOL de cada empresa cliente: cifrados con Data Protection en la tabla `Secret` (o en Key Vault).
- Aislamiento entre empresas (multi-tenant) obligatorio en toda consulta (Etapa 4).

## Paquetes

- `Swashbuckle.AspNetCore` 10.3.x (la 10.1.x arrastraba `Microsoft.OpenApi` con una
  vulnerabilidad alta, GHSA-v5pm-xwqc-g5wc).
- Ojo: **AutoMapper** (usado en peajes) requiere licencia comercial desde la v15; evaluar
  Mapster o mapeo manual antes de agregarlo.