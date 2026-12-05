# InvoiceSystemPE-API — contexto para trabajar

Backend de facturación electrónica SUNAT (Perú). **Plan, glosario, alcance del MVP y
cronograma por etapas:** `ziaron-foundation/13-billing/PLAN-FACTURACION.md` (leer primero).
Frontend: repo `InvoiceSystemPE-UI` (Angular). Las capas y carpetas de solución siguen el esquema de
`LiquidacionPeajesNewBackend`, pero **no se copian sus convenciones**: es un proyecto nuevo y se trabaja
con las prácticas actuales de .NET (sin prefijos ni sufijos heredados). Excepción pedida por el usuario:
`Program.cs` de WebAPI y Worker se mantiene como clase `Program` con `public static async Task Main`, igual
que en peajes (no usar instrucciones de nivel superior).

## Estado

**Etapa 0 completa** (11 nov 2026): estructura de la solución, **modelo de datos** (hoy 39 tablas; una migración
base `ModeloInicial`; `docs/MODELO-DATOS.md`) y **catálogos SUNAT en tablas maestras** con su
carga inicial (`docs/CATALOGOS-SUNAT.md`). Probado por el usuario en SQL Server local: tablas, carga de
catálogos y búsqueda de productos (`GET /api/catalogos/...`).

**Etapa 1 hecha** (integrada en `develop`): cálculo de totales y XML
de factura y boleta. Contexto en `docs/ETAPA-1-CONTEXTO.md` (la sección 12 lleva el avance) y `docs/sunat/`.
Hecho: `Domain/Calculo` (`CalculadoraComprobante`, `MontoEnLetras`, `ComprobanteCalculado`),
`Domain/Validacion` (`ValidadorComprobante`, `Ruc`) y `Sunat/Ubl/FacturaBoletaXmlBuilder` (XML UBL 2.1 sin
firma, validado en pruebas contra los XSD oficiales).

**Etapa 2 cerrada** (13 nov 2026, rama `feature/sunat-emision`, PR a `develop`): series, firma XMLDSig, envío a SUNAT
(`sendBill`), lectura del CDR, estados, reintentos en el Worker, fecha de emisión anterior, factura al crédito y
endpoints para emitir, listar, reenviar y descargar (`docs/ETAPA-2-CONTEXTO.md`). Queda la prueba real contra SUNAT beta
(se hace en la PC de Wilmer: el entorno en la nube no llega a SUNAT).

**Etapa 3 cerrada en código e integrada en `develop`** (PR #7): notas, comunicación de baja, resumen diario,
tickets en el Worker y PDF con QR. Las pruebas manuales, visuales y beta se difirieron para la validación integral.

**Etapa 4 cerrada en código** (rama `feature/etapa-4`): productos, suscripciones y límites, credenciales de
producción en Key Vault y API pública v1 mediante API keys. Las pruebas integrales, la validación con un Key Vault
real y el despliegue quedan diferidos y trazados en `docs/PENDIENTES.md`.

**Etapa 5 cerrada en código:** panel con datos reales y multiempresa, reportes/exportación, alertas, catálogo de
planes y configuración guiada quedaron implementados. El panel interno para catálogos, promociones y cotizaciones
se difiere de forma intencional hasta modelar identidades de plataforma, MFA y auditoría (`docs/MODELO-COMERCIAL.md`).
Las pruebas integrales se ejecutarán al finalizar todas las etapas. Consultar el plan y `docs/PENDIENTES.md` antes de
crear una rama nueva.

**Etapa 6 cerrada en lo funcional** (rama `feature/etapa-6`, 19 nov 2026): confirmación y recuperación por enlace o
código, verificación en dos pasos, reautenticación, avisos y auditoría de seguridad, restablecer y quitar accesos,
celular de respaldo, plantillas de correo, comprobante por correo y alertas
(`docs/ETAPA-6-CONTEXTO.md`). La **Etapa 7** cierra lo funcional del MVP: guía rápida, documentación de integración
pública, enlaces compartibles y correcciones halladas de las etapas 1 a 6. El proveedor real de correo, Azure y pase
a producción permanecen en la última instancia.

**Etapa 8 cerrada en lo funcional** (rama `feature/etapa-8`, 20 nov 2026): GRE remitente y transportista (XML GRE 2.0
completo, validado contra el XSD), webhooks, descarga masiva, SIRE (RVIE oficial), salida y desactivación de empresas,
y operaciones tributarias de la factura: detracción, percepción, retención del IGV, anticipos y exportación
(`docs/ETAPA-8-CONTEXTO.md`). Las mejoras funcionales de seguridad, suscripciones y pagos se desarrollan en la rama
actual `feature/etapa-8`, por indicación de Wilmer (`docs/PLAN-SEGURIDAD-COBROS.md`). Azure, despliegue, proveedores
reales y pruebas integrales/SUNAT beta pasan a la etapa final posterior, prevista como Etapa 10.

**Usuarios, empresas y seguridad** (integrado en `develop`): sesión (`AuthController`,
`Application/Autenticacion`), Mi perfil, registro y edición de empresas (`Application/Empresas`), perfiles con
permisos y usuarios por empresa (`Application/Seguridad`), clientes (`Application/Clientes`) y ubigeos.
Pendientes en `docs/PENDIENTES.md`, sección E (verificación por correo, recuperar contraseña).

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
- Nullable está deshabilitado en todos los proyectos: no usar el operador `!` (`null!`, `valor!.X`), que solo genera el
  mensaje S8970.
- Observabilidad: `TelemetriaSistema` para actividades y métricas propias; exportación con `AddTelemetriaExportable`
  (sección `OpenTelemetry`, apagada por defecto). Nunca agregar a una traza cuerpos, cabeceras, texto SQL, tokens ni datos
  de tarjeta.

Qué va en cada documento: `README.md` describe el proyecto (arquitectura, cómo levantarlo, estado);
este archivo, las reglas y convenciones para desarrollar; `docs/PENDIENTES.md`, lo pendiente y lo dudoso.

## Comandos

```bash
dotnet build InvoiceSystemPE.sln
dotnet test InvoiceSystemPE.sln
dotnet run --project InvoiceSystemPE.WebAPI   # /swagger (Development), /api/health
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
- Entidades en español y **sin sufijo** (`Comprobante`, `Empresa`; base `EntidadAuditable`); tablas en
  singular, PascalCase y sin prefijos (`TB_` no). Claves **identity** (`smallint`/`int`/`bigint`)
  y `IdPublico` (Guid) en lo que expone la API: la API nunca muestra el `Id` interno.
- Toda entidad de una empresa implementa `IPerteneceAEmpresa`; `AppDbContext` le aplica el filtro por
  empresa (`IEmpresaActual`). Sin empresa activa, las consultas no devuelven nada.
- Los códigos de catálogo SUNAT se guardan tal cual (`"01"`, `"PEN"`, `"10"`). Los catálogos viven en
  **tablas maestras** (`Catalogo`, `CatalogoItem`, `ProductoSunat`): consultarlos SIEMPRE con
  `ICatalogosSunat` / `IProductosSunat`. Las clases `CatalogosSunat` y `CodigosProductoSunat` de `Common`
  son solo datos semilla (carga inicial y pruebas): no usarlas en la lógica. En código solo quedan las
  constantes de `Common/Catalogs/Codigos.cs`; no escribir códigos sueltos. `Catalogs/Data` no se edita a
  mano (se regenera con `tools/catalogos/generar_catalogos.py`).
- **Tipos de datos (pedido del usuario):** texto siempre `varchar`/`char` (convención `AreUnicode(false)` en
  `AppDbContext`); nunca `nvarchar`, `text`, `ntext`, `image`, `datetime` ni `money`. Fechas `datetime2`/`date`,
  importes `decimal`. Ver D11 en `docs/MODELO-DATOS.md`.
- Cambio en una entidad ⇒ nueva migración (`dotnet ef migrations add`, ver `docs/MODELO-DATOS.md`).
- Cadena de conexión: `ConnectionStrings:Default` por user-secrets / variable de entorno. Igual `Jwt:Clave`.
- Sesión: el token de acceso (JWT, 15 min) solo lleva `IdPublico` de usuario y empresa y el id de la sesión
  (claims en `ClaimsSesion`); `EmpresaActualMiddleware` fija la empresa activa a partir de él. El token de refresco
  va en la cookie HttpOnly `isp_sesion` y en la base solo su hash.
- **Sesión única** (`Sesion:SesionUnica`): al iniciar sesión se revocan las demás (`MotivoRevocacion.OtraSesion`) y
  `SesionActivaMiddleware` rechaza (401 `sesion-reemplazada`) los tokens de una sesión cerrada. Toda revocación de un
  token lleva su motivo: solo el reuso de uno **renovado** se toma como robo. Con varias empresas, el inicio de sesión
  empieza sin empresa (el frontend pide elegir).
- **Empresa de la pantalla:** si llega la cabecera `X-Empresa` y no es la del token, `EmpresaActualMiddleware`
  responde 409 `empresa-cambiada` (cambió de empresa en otra pestaña) y no ejecuta nada.
- **Autorización por defecto:** la API tiene `FallbackPolicy` (todo endpoint exige token). Un endpoint público se
  marca con `[AllowAnonymous]` a propósito. Límites de peticiones en la sección `RateLimit` (`OpcionesRateLimit`):
  global por usuario o IP, `LimiteAutenticacion` y `LimiteEmision`.
- **Permisos:** códigos en `Common/Seguridad/Permisos.cs` (también la lista de perfiles predefinidos). Viajan en
  el token (claim `permiso`) y cada endpoint de una empresa lleva `[RequierePermiso(Permisos.X)]`, que además
  exige empresa activa. Permiso nuevo ⇒ constante, módulo y, si aplica, perfiles predefinidos (y migración de
  datos para las cuentas existentes).
- **Casos de uso** en `Application/<Modulo>/<Modulo>Service.cs` con su interfaz; devuelven `Resultado<T>`
  (`Application/Comun`) y los controladores heredan de `ApiController`, que lo traduce a 400/403/404/409 con
  `ProblemDetails`. Mensajes de error en lenguaje claro para el usuario final; errores de campo en camelCase.
- Datos de una empresa: siempre de la **empresa activa** (`ApiController.EmpresaActual`), nunca un `empresaId`
  recibido del cliente.
- **Emisión:** el número de la serie se toma con `IRepositorioSeries.TomarSiguienteNumeroAsync` dentro de la
  transacción de `IRepositorioComprobantes.IniciarTransaccionAsync` y **después** de validar (sin saltos ni
  duplicados). Todo envío a SUNAT pasa por `IEnvioComprobantes` (control de concurrencia con `RowVersion`: la API y
  el Worker nunca envían lo mismo dos veces). Fechas: `FechaEmision` en hora de Perú (`HoraPeru`); `FechaEnvio`,
  `FechaRespuesta` y `ProximoIntento` en UTC.
- **SUNAT:** códigos de retorno solo con `CodigosRetornoSunat` (traduce a mensajes claros y clasifica: aceptado,
  rechazado, no recibido o error temporal). `Sunat/Errores/Data` no se edita a mano (`tools/sunat/generar_codigos_retorno.py`).
- **Credenciales SUNAT** solo con `ICredencialesSunat`: en beta, `MODDATOS` y certificado de prueba; en producción,
  secretos de la configuración (user-secrets / Key Vault) con los nombres de `EmpresaCredencial`. Nunca en la base
  de datos ni en el repo. Archivos (XML y CDR) solo con `IAlmacenamientoArchivos`.
- **Operaciones de la factura:** importes con `OperacionesTributarias` (`Domain/Calculo`) y reglas en
  `ValidadorComprobante.Operaciones.cs`; anticipos con `ComprobanteAnticipo` (un anticipo se descuenta una sola vez) y
  cuotas hasta el **neto pendiente** (total − detracción − retención). Códigos solo con las constantes de `Codigos.cs`
  (`TipoOperacion`, `CargoDescuento`, `TipoDocumentoRelacionado`).
- **GRE:** reglas en `ReglasGuiaRemision` (las replica `guia-remision.model.ts` de la UI) y contrato en
  `docs/ETAPA-8-GRE-INTEGRACION.md`. Los errores de listas van como `items[0].cantidad`.
- **Correos:** solo con `IServicioCorreo.EnviarAsync(MensajeCorreo)`. Correo nuevo = un `record` en `Domain/Correo` y
  su plantilla (`Infrastructure/Correo/Plantillas/<nombre>.html` y `.txt`, dentro de `base`), registrado en
  `PlantillasCorreo`. Nunca HTML armado en la lógica ni remitentes, URLs o claves en el código (sección `Correo`). El
  medio es `IEnvioCorreo` (`Deshabilitado`, `CarpetaLocal` en Development; el proveedor real va en la Etapa 7).
- **Acciones críticas** (perfiles, accesos, API keys, credenciales SUNAT y lo que se agregue de ese nivel) llevan
  `[RequiereReautenticacion]`. Los eventos de seguridad de
  la cuenta pasan por `IAvisosSeguridad` (auditoría + aviso por correo) con acciones de `AccionesAuditoria`; nunca se
  guardan secretos ni códigos en la auditoría.
- **Quitar un acceso** es baja lógica (`EmpresaUsuario.BajaEl`): toda consulta de accesos filtra `BajaEl == null`.
- **Seguridad transversal** (`docs/SEGURIDAD.md`): las cabeceras las pone `CabecerasSeguridadMiddleware`; no
  quitarlas por endpoint. Toda URL que venga de un usuario se valida con `DireccionesRed.EsHostPublico` y se llama con
  un `HttpClient` que use `EnvioWebhooks.CrearManejador` (IP pública al conectar, sin redirecciones). Endpoints que lean
  la cookie de sesión llevan `[OrigenConfiable]`. El límite global de cuerpo es 1 MB: un endpoint que reciba más sube el
  suyo con `[RequestSizeLimit]`. IP del cliente detrás de un proxy solo con la sección `ProxyInverso`; llaves de Data
  Protection con `AddProteccionDatos` (sección `ProteccionDatos`).
- WebAPI y Application generan su archivo de documentación XML: los comentarios `///` de controladores y modelos
  salen en Swagger. Documentar cada endpoint, caso de uso y modelo público.

### Estilo de código (acordado con Wilmer, 2 dic 2026)

Sin `.editorconfig`: Visual Studio usa sus reglas por defecto y SonarLint las suyas. Para verlas todas sin abrir cada
archivo: Opciones → C# → Avanzado → análisis en segundo plano: "Toda la solución". Meta: **0 advertencias y 0 mensajes**.

| Elemento | Estilo | Ejemplo |
|---|---|---|
| Clases, records, interfaces (`I`), enums, métodos, propiedades, eventos | PascalCase | `CrearAsync`, `RazonSocial`, `IEnvioWebhooks` |
| Constantes (`const`) y campos `static readonly` | PascalCase (no MAYÚSCULAS) | `ClaveMaximo`, `OpcionesJson` |
| Variables locales, parámetros y elementos de tuplas desarmadas | camelCase | `total`, `var (items, total) = ...` |
| Campos privados de instancia | `_camelCase` | `_protector` |

Además:

- `namespace X;` de archivo (sin llaves). `sealed` en clases que no se heredan y `record` para datos de entrada y salida.
- **Listas:** como pide Visual Studio (IDE0305), una consulta LINQ se materializa con la expresión de colección
  `[.. consulta]` (equivale a `.ToList()` / `.ToArray()` según el tipo de destino; `..` = "todos los elementos de").
  `.ToHashSet()` y `.ToDictionary()` se mantienen. Listas literales cortas: `["a", "b"]` o `[]`.
- **Validaciones con `if` y llaves** (guard clauses: `if (...) { return ...; }` y luego el caso normal). El ternario solo
  para elecciones simples de una línea; nunca encadenado ni con `throw` dentro.
- Constructores primarios cuando la clase solo guarda dependencias (`public sealed class X(IRepo repo)`).
- Logs con valores calculados dentro de `if (logger.IsEnabled(LogLevel.Information))`; `JsonSerializerOptions` en un campo
  `static readonly`, nunca creado en cada llamada.
- Pruebas: `using (Assert.EnterMultipleScope()) { ... }` para agrupar aserciones; arreglos esperados en campos
  `static readonly` con nombre claro (`ErroresPagador`); dependencias entre pruebas con `[DependsOnTest]` (no `Order`).
- DTO de un servicio externo: propiedades en PascalCase con `[JsonPropertyName("nombre_externo")]`.
- Las migraciones (`Migrations/*.cs`) son código generado: no se analizan ni se editan a mano.
- Sin archivos de supresión globales: una regla que no aplique se apaga en el propio código, en el lugar puntual, con
  `[SuppressMessage(..., Justification = "...")]` o `#pragma warning disable` y su motivo.

## Flujo de ramas

`feature/*` → PR → `develop` (staging) → PR → `main` (producción). `hotfix/*` sale de `main`
y vuelve a `main` y `develop`. `main` y `develop` protegidas (solo por PR). El CI
(`.github/workflows/ci.yml`) compila y prueba cada PR.

## Seguridad (obligatorio)

- **Nunca** subir secretos al repo: cadenas de conexión con contraseña, claves JWT,
  certificados `.pfx`, usuarios/claves SOL, API keys. En local: `dotnet user-secrets`;
  en Azure: Key Vault / variables de entorno. `appsettings.json` solo con valores no sensibles.
- Certificados y claves SOL de cada empresa cliente: cifrados en Key Vault (Etapa 4).
- Aislamiento entre empresas (multi-tenant) obligatorio en toda consulta (Etapa 4).

## Paquetes

- `Swashbuckle.AspNetCore` 10.3.x (la 10.1.x arrastraba `Microsoft.OpenApi` con una
  vulnerabilidad alta, GHSA-v5pm-xwqc-g5wc).
- Ojo: **AutoMapper** (usado en peajes) requiere licencia comercial desde la v15; evaluar
  Mapster o mapeo manual antes de agregarlo.