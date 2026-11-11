# InvoiceSystemPE-API — contexto para trabajar

Backend de facturación electrónica SUNAT (Perú). **Plan, glosario, alcance del MVP y
cronograma por etapas:** `ziaron-foundation/13-billing/PLAN-FACTURACION.md` (leer primero).
Frontend: repo `InvoiceSystemPE-UI` (Angular). Arquitectura tomada de
`LiquidacionPeajesNewBackend` (mismas capas, carpetas de solución y estilo de `Program`).

## Estado

Etapa 0: hecho la estructura de la solución, el **modelo de datos** (21 tablas, migración
`ModeloInicial`; ver `docs/MODELO-DATOS.md`) y los **catálogos SUNAT** (Anexo 8 y catálogo 25, tomados
del Excel oficial de reglas de validación del 26.08.2026; ver `docs/CATALOGOS-SUNAT.md`, que también
resume los cambios de validación que entran el 01/01/2027).
Aún NO hay lógica de negocio ni integración con SUNAT. La base de datos se crea desde cero.

**Pendientes para cerrar la Etapa 0** (rama `feature/data-model`; NO abrir PR ni integrar hasta
completarlos, por indicación del usuario):

1. Ejecutar la migración `ModeloInicial` en SQL Server local y confirmar las 21 tablas (lo hace el usuario).
2. **Migrar los catálogos a tablas maestras** (`Catalogo`, `CatalogoItem`, `ProductoSunat`): el usuario no
   quiere catálogos en código ni en memoria como fuente principal (`docs/MODELO-DATOS.md`, sección 10).
3. Probar todo junto; recién entonces PR `feature/data-model` → `develop`, y luego `develop` → `main`.

**Etapa 1 (no iniciada):** el contexto ya está preparado en `docs/ETAPA-1-CONTEXTO.md` y `docs/sunat/`
(reglas de validación por campo y documentos oficiales). No escribir código de la Etapa 1 hasta que la
Etapa 0 esté integrada. El producto saldrá en 2027: trabajar siempre con las reglas vigentes desde el
01/01/2027.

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
- Configuración común en `Directory.Build.props` (Nullable, ImplicitUsings, LangVersion y la
  **"firma" de la empresa**: Company/Authors/Copyright). Los proyectos y namespaces NO llevan
  el nombre de la empresa a propósito: si cambia, se edita solo `Directory.Build.props`.
- `TargetFramework` en cada `.csproj` (visible en Visual Studio). SDK fijado en `global.json`.
- JSON de la API en camelCase (estándar para APIs públicas; en peajes se usa
  `PropertyNamingPolicy = null`).
- Errores no controlados → `ExceptionMiddleware` responde `ProblemDetails` con `traceId`
  (sin detalles internos).
- Pruebas con NUnit (como en peajes).
- Entidades en español con sufijo `Entity`; tablas en singular. Claves **identity** (`smallint`/`int`/`bigint`)
  y `IdPublico` (Guid) en lo que expone la API: la API nunca muestra el `Id` interno.
- Toda entidad de una empresa implementa `IPerteneceAEmpresa`; `AppDbContext` le aplica el filtro por
  empresa (`IEmpresaActual`). Sin empresa activa, las consultas no devuelven nada.
- Los códigos de catálogo SUNAT se guardan tal cual (`"01"`, `"PEN"`, `"10"`). Usar las constantes de
  `Common/Catalogs/Codigos.cs` y validar con `CatalogosSunat` / `CodigosProductoSunat`; no escribir códigos
  sueltos ni editar a mano `Catalogs/Data` (se regenera con `tools/catalogos/generar_catalogos.py`).
- Cambio en una entidad ⇒ nueva migración (`dotnet ef migrations add`, ver `docs/MODELO-DATOS.md`).
- Cadena de conexión: `ConnectionStrings:Default` por user-secrets / variable de entorno.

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
