# InvoiceSystemPE-API

Backend del sistema de **facturación electrónica SUNAT (Perú)**: emisión de facturas, boletas, notas de
crédito y débito, resumen diario y comunicación de baja, con **panel web multiempresa**
(repo `InvoiceSystemPE-UI`) y **API pública** para integradores.

> Plan del producto, glosario y cronograma: `ziaron-foundation/13-billing/PLAN-FACTURACION.md`.

## Estado del proyecto

| Etapa | Contenido | Estado |
|---|---|---|
| 0 | Estructura de la solución | Hecho (en `develop`) |
| 0 | Modelo de datos: 24 tablas y migraciones | Hecho y probado en SQL Server (`feature/data-model`) |
| 0 | Catálogos SUNAT (Anexo 8 y código de producto) en tablas maestras, con consulta por API | Hecho y probado (`feature/data-model`) |
| 1 | Cálculo de totales y XML de factura y boleta | Hecho en `feature/invoice-xml`: cálculo, monto en letras, validador previo al envío y XML sin firma validado contra los XSD (`docs/ETAPA-1-CONTEXTO.md`, sección 12). Falta integrarlo a `develop` |
| 2–7 | Firma y envío, notas y resúmenes, multiempresa y API, panel, Azure, cierre | Pendiente |

### Pendientes para cerrar la Etapa 0

- [x] Aplicar las migraciones en SQL Server local (24 tablas).
- [x] Cargar los catálogos y confirmar los conteos.
- [x] Probar la búsqueda de productos por texto contra SQL Server.
- [ ] Pull request `feature/data-model` → `develop`, y luego `develop` → `main`.

La lista completa, con las dudas por confirmar, está en `docs/PENDIENTES.md`.

## Documentación

| Documento | Contenido |
|---|---|
| `CLAUDE.md` | Contexto, convenciones y reglas para trabajar en el repo |
| `docs/PENDIENTES.md` | Pendientes, dudas por confirmar y hallazgos ya confirmados |
| `docs/MODELO-DATOS.md` | Tablas, relaciones, decisiones de diseño y comandos de base de datos |
| `docs/CATALOGOS-SUNAT.md` | Catálogos: origen, uso, actualización y cambios de validación de 2027 |
| `docs/ETAPA-1-CONTEXTO.md` | Estructura del XML, reglas de cálculo y casos de prueba para la Etapa 1 |
| `docs/sunat/REGLAS-FACTURA.md`, `REGLAS-BOLETA.md` | Validaciones de SUNAT por campo, con sus códigos de error |
| `docs/sunat/fuentes/` | Documentos oficiales de SUNAT usados como base |

## Requisitos

- .NET SDK 10 (ver `global.json`)
- SQL Server (Developer o Express en local; Azure SQL en staging y producción)

## Ejecutar

```bash
dotnet restore
dotnet build InvoiceSystemPE.sln
dotnet test InvoiceSystemPE.sln
dotnet run --project InvoiceSystemPE.WebAPI     # API → /swagger (solo en Development), /api/health, /api/catalogos
dotnet run --project InvoiceSystemPE.Worker     # Procesos en segundo plano
```

### Base de datos

```bash
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Database=InvoiceSystemPE;Trusted_Connection=True;TrustServerCertificate=True" --project InvoiceSystemPE.WebAPI
dotnet ef database update --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI
dotnet run --project InvoiceSystemPE.WebAPI     # la primera vez carga los catálogos SUNAT en sus tablas
```

La cadena de conexión queda en la máquina de cada desarrollador (user-secrets), nunca en el repo.

## Arquitectura (Clean Architecture)

Proyectos en la raíz, agrupados en carpetas de solución:

| Carpeta de solución | Proyecto | Responsabilidad |
|---|---|---|
| 1. Domain Layer | `InvoiceSystemPE.Domain` | Entidades, interfaces y reglas de negocio (cálculo de totales e IGV) |
| | `InvoiceSystemPE.Common` | Enums, constantes de códigos SUNAT y datos semilla de los catálogos |
| 2. Infrastructure Layer | `InvoiceSystemPE.Infrastructure` | EF Core + SQL Server, repositorios, almacenamiento, secretos (Key Vault), correo |
| | `InvoiceSystemPE.Sunat` | XML UBL 2.1, firma digital, ZIP, cliente SOAP SUNAT/OSE, lectura del CDR |
| | `InvoiceSystemPE.Documents` | Representación impresa: PDF A4, ticket 80 mm, QR |
| 3. Application Layer | `InvoiceSystemPE.Application` | Casos de uso, DTOs, validaciones, mapeos |
| 4. Presentation Layer | `InvoiceSystemPE.WebAPI` | Endpoints REST, middleware, autenticación (JWT y API keys), Swagger |
| | `InvoiceSystemPE.Worker` | Segundo plano: envíos a SUNAT, reintentos, tickets, resumen diario |
| 5. Tests | `InvoiceSystemPE.UnitTests` | Pruebas unitarias y de arquitectura |
| | `InvoiceSystemPE.IntegrationTests` | Pruebas de la API y del modelo de datos |

**Dependencias entre capas** (las verifican las pruebas de arquitectura):

```
Common  ←  Domain  ←  Application
              ↑
   Infrastructure · Sunat · Documents
              ↑
        WebAPI · Worker   (únicos que conocen todas las capas)
```

### Modelo de datos

24 tablas en cuatro grupos (detalle en `docs/MODELO-DATOS.md`):

- **Plataforma:** Plan, Cuenta, Suscripcion, Usuario, CuentaUsuario, ApiKey, Auditoria.
- **Empresa:** Empresa, EmpresaCredencial, EmpresaUsuario, Serie, Cliente, Producto.
- **Catálogos SUNAT (globales):** Catalogo, CatalogoItem, ProductoSunat.
- **Emisión:** Comprobante, ComprobanteItem, ComprobanteCuota, ResumenDiario y su detalle,
  ComunicacionBaja y su detalle, EnvioSunat.

Puntos clave: claves identity e `IdPublico` (Guid) para la API; aislamiento automático por empresa;
ninguna tabla guarda certificados ni claves (solo el nombre del secreto en Key Vault); los comprobantes
nunca se borran.

### Estructura de carpetas

```
InvoiceSystemPE.Common/          Enums/ · Constants/ · Catalogs/ (constantes de códigos y datos semilla)
InvoiceSystemPE.Domain/          Entities/ · Interfaces/
InvoiceSystemPE.Application/     Services/ · DTOs/ · Mappings/ · Validators/ · Settings/ · ServiceCollection/
InvoiceSystemPE.Infrastructure/  DataAccess/EFCore/ (Contexts, Configurations, Migrations, Initializers) · DataAccess/Repositories/ · Storage/ · Secrets/ · Email/
InvoiceSystemPE.Sunat/           Ubl/ · Signing/ · Packaging/ · Client/ · Cdr/
InvoiceSystemPE.Documents/       Pdf/ · Qr/
InvoiceSystemPE.WebAPI/          Controllers/ · Middleware/ · Program.cs
InvoiceSystemPE.Worker/          Jobs/ · Program.cs
InvoiceSystemPE.UnitTests/       Architecture/ · Catalogs/
InvoiceSystemPE.IntegrationTests/ Api/ · Persistence/
docs/                            Documentación y fuentes de SUNAT
tools/catalogos/                 Script que genera los datos de catálogos desde los Excel de SUNAT
```

## Flujo de ramas (Git Flow simplificado)

```
feature/*  ──PR──▶  develop  ──PR──▶  main
                     (staging)         (producción)
hotfix/*   sale de main ──PR──▶ main y develop
```

- `main` y `develop` están protegidas: todo cambio entra por **pull request**.
- Una o dos ramas `feature/*` por etapa; `main` se actualiza al cerrar cada etapa.
- Cada PR ejecuta el pipeline de CI (`.github/workflows/ci.yml`): compilación + pruebas.

## Seguridad

- Nunca se suben secretos: cadenas de conexión con contraseña, claves JWT, certificados `.pfx`,
  usuarios o claves SOL, API keys. En local, `dotnet user-secrets`; en Azure, Key Vault.
- Los certificados y claves SOL de cada empresa cliente se guardan cifrados en Key Vault.
- Toda consulta a datos de una empresa se filtra por la empresa activa.

---

Desarrollado por ZIARON Technologies.
