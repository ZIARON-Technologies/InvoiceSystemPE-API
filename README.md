# InvoiceSystemPE-API

Backend del sistema de **facturación electrónica SUNAT (Perú)**: emisión de facturas, boletas, notas de
crédito y débito, resumen diario y comunicación de baja, con **panel web multiempresa**
(repo `InvoiceSystemPE-UI`) y **API pública** para integradores.

> Plan del producto, glosario y cronograma: `ziaron-foundation/13-billing/PLAN-FACTURACION.md`.

## Estado del proyecto

| Etapa | Contenido | Estado |
|---|---|---|
| 0 | Estructura de la solución | Hecho (en `develop`) |
| 0 | Modelo de datos: 25 tablas y migraciones | Hecho y probado en SQL Server |
| 0 | Catálogos SUNAT (Anexo 8 y código de producto) en tablas maestras, con consulta por API | Hecho y probado |
| 1 | Cálculo de totales y XML de factura y boleta | Hecho (en `develop`): cálculo, monto en letras, validador previo al envío y XML sin firma validado contra los XSD (`docs/ETAPA-1-CONTEXTO.md`, sección 12) |
| 4 (adelantado) | Usuarios y sesión, registro de empresas, perfiles y permisos, usuarios por empresa, Mi perfil, clientes, ubigeos | Hecho (en `develop`). Falta: verificación por correo y recuperación de contraseña (`docs/PENDIENTES.md`, sección E) |
| 2 | Series, firma, envío a SUNAT, CDR, reintentos y endpoints de emisión; fecha anterior y factura al crédito | **Cerrada** (13 nov 2026, `docs/ETAPA-2-CONTEXTO.md`). Queda la prueba real en SUNAT beta (`docs/PENDIENTES.md`, F1) |
| 3 | Notas de crédito y débito, comunicación de baja, resumen diario, tickets en el Worker, PDF A4 y ticket con QR | **Cerrada en código** (integrada en `develop`); validación integral diferida |
| 4 | Productos, suscripciones y límites, credenciales de producción mediante Key Vault y API pública v1 con API keys | **Cerrada en código** (rama `feature/etapa-4`); faltan pruebas integrales, Key Vault real y despliegue |
| 5 | Panel con datos reales, multiempresa, alertas, reporte/exportación, catálogo de planes y configuración guiada | **Cerrada en código**; pruebas integrales diferidas. Operaciones comerciales/pagos: `docs/MODELO-COMERCIAL.md` |
| 6–7 | Azure, operaciones internas y cierre | Pendiente (alcance actualizado en el plan) |

La lista completa, con las dudas por confirmar, está en `docs/PENDIENTES.md`.

## Documentación

| Documento | Contenido |
|---|---|
| `CLAUDE.md` | Contexto, convenciones y reglas para trabajar en el repo |
| `docs/PENDIENTES.md` | Pendientes, dudas por confirmar y hallazgos ya confirmados |
| `docs/MODELO-DATOS.md` | Tablas, relaciones, decisiones de diseño y comandos de base de datos |
| `docs/CATALOGOS-SUNAT.md` | Catálogos: origen, uso, actualización y cambios de validación de 2027 |
| `docs/ETAPA-1-CONTEXTO.md` | Estructura del XML, reglas de cálculo y casos de prueba para la Etapa 1 |
| `docs/ETAPA-2-CONTEXTO.md` | Series, firma, envío a SUNAT, estados, reintentos y cómo probar contra beta |
| `docs/ETAPA-3-CONTEXTO.md` | Plan de la Etapa 3: notas, baja, resumen diario, PDF; qué ya existe y no se repite |
| `docs/ETAPA-3-VALIDACION.md` | Estado verificable, lista de validación y prompt de relevo de la Etapa 3 |
| `docs/API-PUBLICA-V1.md` | Guía de integración pública versionada y seguridad de API keys |
| `docs/publico/v1/` | Contratos y muestras aislados para integradores de la API pública v1 |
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
dotnet run --project InvoiceSystemPE.Worker     # Envía a SUNAT los pendientes y reintenta (usa los mismos user-secrets)
```

### Base de datos

```bash
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Database=InvoiceSystemPE;Trusted_Connection=True;TrustServerCertificate=True" --project InvoiceSystemPE.WebAPI
dotnet ef database update --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI
dotnet run --project InvoiceSystemPE.WebAPI     # la primera vez carga los catálogos SUNAT en sus tablas
```

La cadena de conexión queda en la máquina de cada desarrollador (user-secrets), nunca en el repo.

### Inicio de sesión (JWT)

Los tokens de acceso se firman con `Jwt:Clave`. En Development, si no está configurada, la API genera una
clave temporal al arrancar (las sesiones se cierran al reiniciarla). Para que duren entre reinicios, una
clave propia de al menos 32 caracteres, solo en tu máquina:

```bash
dotnet user-secrets set "Jwt:Clave" "<texto aleatorio de 64 caracteres>" --project InvoiceSystemPE.WebAPI
dotnet user-secrets set "Sunat:Beta:UsuarioSol" "TU_USUARIO_SOL_BETA" --project InvoiceSystemPE.WebAPI
dotnet user-secrets set "Sunat:Beta:ClaveSol" "TU_CLAVE_SOL_BETA" --project InvoiceSystemPE.WebAPI
```

Fuera de Development la API no arranca sin `Jwt:Clave` (va en Key Vault o en variables de entorno).

| Endpoint | Qué hace |
|---|---|
| `POST /api/auth/registro` | Crea el usuario (con su propia cuenta) y abre la sesión |
| `POST /api/auth/iniciar-sesion` | Correo y contraseña. 5 intentos fallidos bloquean 15 minutos. Cierra la sesión que el usuario tenga en otro navegador (sesión única). Con varias empresas responde sin empresa (`totalEmpresas` > 1) para que el usuario elija |
| `POST /api/auth/renovar` | Nueva sesión con la cookie `isp_sesion` (rotación del token de refresco) |
| `POST /api/auth/cerrar-sesion` | Revoca la sesión de ese navegador y borra la cookie |
| `POST /api/auth/empresa` | Cambia la empresa activa (requiere token) |
| `POST /api/auth/recuperar-clave` | Responde 202; el envío del correo está pendiente |
| `POST /api/auth/cambiar-clave` | Cambia la contraseña (también la temporal) y cierra las sesiones de otros navegadores |
| `GET /api/empresas?buscar=&top=&pagina=` | Empresas del usuario, por RUC o razón social, paginadas (requiere token) |

**Sesión única y varias pestañas.** El token de acceso lleva la sesión (claim `sid`); `SesionActivaMiddleware`
responde 401 con `codigo = "sesion-reemplazada"` si esa sesión se cerró (por ejemplo, porque el usuario entró desde
otro navegador). Se desactiva con `Sesion:SesionUnica = false`. Además, el frontend manda en cada llamada la empresa
que muestra la pantalla (`X-Empresa`); si no es la del token, `EmpresaActualMiddleware` responde 409 con
`codigo = "empresa-cambiada"` y no ejecuta nada.

Con sesión (token), y el permiso indicado en la empresa activa:

| Endpoint | Permiso | Qué hace |
|---|---|---|
| `GET` / `PUT /api/perfil` | — | Mi perfil: nombres, apellidos y teléfono |
| `POST /api/empresas` | — | Registra una empresa en la cuenta del usuario, que queda como administrador |
| `GET /api/empresas/actual` | — | Datos de la empresa activa |
| `PUT /api/empresas/actual` | `empresa.editar` | Edita la empresa activa (el RUC no cambia) |
| `GET /api/catalogos/ubigeos?buscar=` | — | Distritos por nombre o código (ubigeo INEI) |
| `GET /api/clientes?buscar=&incluirInactivos=&pagina=&tamano=` | `clientes.ver` | Clientes de la empresa activa |
| `POST` / `PUT /api/clientes`, `PUT /api/clientes/{id}/estado` | `clientes.editar` | Registrar, editar, activar o desactivar |
| `/api/seguridad/permisos`, `/perfiles`, `/usuarios` | `seguridad.administrar` | Perfiles con sus permisos y usuarios con acceso a la empresa |

Todo endpoint exige sesión salvo los marcados con `[AllowAnonymous]` (registro, inicio y cierre de sesión, renovar,
recuperar contraseña y `/api/health`): es la política por defecto de la API, así un controlador nuevo no queda
abierto por olvido. Los permisos van en el token (`permiso`, uno por código) y se exigen con `[RequierePermiso]`. Quien entra
con una contraseña temporal solo puede usar `/api/auth` y `/api/perfil` hasta cambiarla.

El token de acceso (15 minutos) va en la respuesta y el frontend lo guarda solo en memoria; el de refresco
(7 días) va en una cookie HttpOnly, Secure y SameSite=Strict limitada a `/api/auth`. Por eso el frontend
llama a la API desde su mismo origen (proxy de `ng serve` en desarrollo). Límites de peticiones (sección `RateLimit`):
120 por minuto por usuario (o por IP sin sesión) en toda la API, 10 por minuto por IP en registro, inicio de sesión y
recuperar contraseña, y 30 emisiones o reenvíos por minuto por usuario.

### Emisión y envío a SUNAT

Por defecto cada empresa emite en el **ambiente beta** de SUNAT, con el usuario de prueba `MODDATOS` y un
certificado autofirmado que la API genera en memoria: no hace falta configurar nada para probar. Los XML firmados y
los CDR se guardan en `%LOCALAPPDATA%\InvoiceSystemPE\archivos` (configurable en `Almacenamiento:RutaLocal`).
Detalle, configuración y pasos de prueba: `docs/ETAPA-2-CONTEXTO.md`.

| Endpoint | Permiso | Qué hace |
|---|---|---|
| `GET /api/series` | `comprobantes.emitir` o `empresa.editar` | Series de la empresa activa |
| `POST /api/series`, `PUT /api/series/{tipo}/{codigo}/estado` | `empresa.editar` | Crear, activar o desactivar una serie |
| `POST /api/comprobantes` | `comprobantes.emitir` | Emite una factura o boleta, la firma y la envía a SUNAT. Fecha de emisión opcional (hasta 3 días atrás); factura al contado o al crédito con cuotas |
| `GET /api/comprobantes`, `GET /api/comprobantes/{id}` | `comprobantes.ver` | Lista con filtros y detalle con el estado en SUNAT |
| `POST /api/comprobantes/{id}/reenviar` | `comprobantes.emitir` | Reenvía uno con error de envío |
| `GET /api/comprobantes/{id}/xml`, `/cdr` | `comprobantes.ver` | Descarga el XML firmado o la constancia de SUNAT |

Si SUNAT no responde, el comprobante queda en `ErrorEnvio` y el Worker lo reintenta con espera creciente.

Al emitir, el cliente se completa con su RUC o DNI (`GET /api/clientes/consultar`): primero entre los clientes de la
empresa y luego en SUNAT o RENIEC mediante Decolecta. Para activar esa consulta externa, guarda el token en
user-secrets: `dotnet user-secrets set "ConsultaDocumentos:Token" "TU_TOKEN" --project InvoiceSystemPE.WebAPI`.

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

28 tablas en cuatro grupos (detalle en `docs/MODELO-DATOS.md`):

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
InvoiceSystemPE.Sunat/           Ubl/ · Signing/ · Packaging/ · Client/ · Cdr/ · Errores/
InvoiceSystemPE.Documents/       Pdf/ · Qr/
InvoiceSystemPE.WebAPI/          Controllers/ · Middleware/ · Program.cs
InvoiceSystemPE.Worker/          Jobs/ · Program.cs
InvoiceSystemPE.UnitTests/       Architecture/ · Catalogs/
InvoiceSystemPE.IntegrationTests/ Api/ · Persistence/
docs/                            Documentación y fuentes de SUNAT
tools/catalogos/                 Script que genera los datos de catálogos desde los Excel de SUNAT
tools/sunat/                     Script que genera la lista de códigos de retorno de SUNAT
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