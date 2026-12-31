# InvoiceSystemPE-API

Backend del sistema de **facturación electrónica SUNAT (Perú)**: emisión de facturas, boletas, notas de
crédito y débito, resumen diario y comunicación de baja, con **panel web multiempresa**
(repo `InvoiceSystemPE-UI`) y **API pública** para integradores.

> Plan del producto, glosario y cronograma: `ziaron-foundation/03-products/invoice-system/PLAN-FACTURACION.md`.

## Estado del proyecto

| Etapa | Contenido | Estado |
|---|---|---|
| 0 | Estructura de la solución | Hecho (en `develop`) |
| 0 | Modelo de datos y migración inicial única | Hecho y probado en SQL Server |
| 0 | Catálogos SUNAT (Anexo 8 y código de producto) en tablas maestras, con consulta por API | Hecho y probado |
| 1 | Cálculo de totales y XML de factura y boleta | Hecho (en `develop`): cálculo, monto en letras, validador previo al envío y XML sin firma validado contra los XSD (`docs/EMISION-SUNAT.md`, sección 1) |
| 4 (adelantado) | Usuarios y sesión, registro de empresas, perfiles y permisos, usuarios por empresa, Mi perfil, clientes, ubigeos | Hecho (en `develop`); confirmación y recuperación de cuenta implementadas posteriormente en la etapa 6 |
| 2 | Series, firma, envío a SUNAT, CDR, reintentos y endpoints de emisión; fecha anterior y factura al crédito | **Cerrada** (13 nov 2026, `docs/EMISION-SUNAT.md`). Queda la prueba real en SUNAT beta (`docs/PENDIENTES.md`, sección 3) |
| 3 | Notas de crédito y débito, comunicación de baja, resumen diario, tickets en el Worker, PDF A4 y ticket con QR | **Cerrada en código** (integrada en `develop`); validación integral diferida |
| 4 | Productos, suscripciones y límites, credenciales de producción mediante Key Vault y API pública v1 con API keys | **Cerrada en código** (rama `feature/etapa-4`); faltan pruebas integrales, Key Vault real y despliegue |
| 5 | Panel con datos reales, multiempresa, alertas, reporte/exportación, catálogo de planes y configuración guiada | **Cerrada en código**; pruebas integrales diferidas. Operaciones comerciales/pagos: `docs/MODELO-COMERCIAL.md` |
| 6 | Correo, seguridad operativa y preparación Azure | **Cerrada en lo funcional** (local): confirmación y recuperación por enlace o código, verificación en dos pasos, reautenticación, avisos y auditoría de seguridad, restablecer y quitar accesos, celular de respaldo, plantillas de correo, comprobante por correo y alertas de certificado. Proveedores, Azure y validaciones externas al final (`docs/SEGURIDAD.md`, `docs/PLANTILLAS-CORREO.md`) |
| 7 | Cierre funcional del MVP: guía rápida, guía de integración pública, enlaces compartibles y correcciones funcionales | Integrada en `develop`. Proveedores, Azure y pase a producción siguen diferidos |
| 8 | GRE remitente y transportista, webhooks, descarga masiva, SIRE, salida y desactivación de empresas | Cerrada en lo funcional (`feature/etapa-8`, 20 nov 2026); validación SFS/SUNAT diferida a la etapa final (`docs/GUIAS-REMISION.md`, `docs/EMISION-SUNAT.md` sección 4) |
| 8 | Suscripciones, cobros (pasarelas apagadas), panel de plataforma, auditoría y observabilidad | Hecho en código (`feature/etapa-8`); validación con proveedores pendiente (`docs/COBROS.md`) |

La lista completa, con las dudas por confirmar, está en `docs/PENDIENTES.md`.

## Documentación

La documentación vigente, sus rutas y los antecedentes que deben conservarse se organizan en
[`docs/README.md`](docs/README.md). La guía para integradores está en
[`docs/publico/v1/API-PUBLICA-V1.md`](docs/publico/v1/API-PUBLICA-V1.md). Las protecciones de seguridad y su
configuración por entorno, en [`docs/SEGURIDAD.md`](docs/SEGURIDAD.md).

## Requisitos

- .NET SDK 11 y la herramienta `dotnet-ef` en la misma versión que EF Core del proyecto (11.0.1)
- SQL Server (Developer o Express en local; Azure SQL en staging y producción)

## Levantar el proyecto (guía rápida)

Todos los comandos se ejecutan desde la carpeta de la solución (`InvoiceSystemPE-API`).

**1. Una sola vez por máquina**

```bash
dotnet tool install --global dotnet-ef --version 11.0.1   # o, si ya la tienes: dotnet tool update --global dotnet-ef --version 11.0.1
dotnet ef --version                                        # debe mostrar 11.0.1
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Database=InvoiceSystemPE;Trusted_Connection=True;TrustServerCertificate=True" --project InvoiceSystemPE.WebAPI
```

La API y el Worker comparten los mismos user-secrets (mismo `UserSecretsId`): lo que se configura con
`--project InvoiceSystemPE.WebAPI` vale para los dos. Las demás claves (JWT, SOL beta, consulta de documentos) están
en las secciones siguientes.

**2. Base de datos (cuando hay una migración nueva o la base está vacía)**

```bash
dotnet ef migrations has-pending-model-changes --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI
dotnet ef database update --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI
```

El primero debe decir que no hay cambios pendientes; si los hay, no aplicar y revisar el modelo.

**3. Compilar y probar**

```bash
dotnet build InvoiceSystemPE.sln
dotnet test InvoiceSystemPE.sln
```

**4. Levantar: dos terminales, una para cada proceso**

```bash
# Terminal 1: la API → https://localhost:7176 (/swagger solo en Development, /api/health y /api/health/ready)
dotnet run --project InvoiceSystemPE.WebAPI --launch-profile https

# Terminal 2: el Worker (segundo plano: envíos y reintentos a SUNAT, tickets, resumen diario,
# avisos por correo, reservas de cupón vencidas). No abre ningún puerto; se detiene con Ctrl+C.
dotnet run --project InvoiceSystemPE.Worker
```

La primera vez que arranca, la API carga los catálogos SUNAT en sus tablas. Sin el Worker la API funciona, pero lo que
queda pendiente (reintentos, tickets de resumen y baja, avisos) no avanza.

En Visual Studio: clic derecho en la solución → *Configurar proyectos de inicio* → *Varios proyectos de inicio* →
`InvoiceSystemPE.WebAPI` y `InvoiceSystemPE.Worker` en *Iniciar*. F5 levanta los dos.

**5. Frontend:** en `InvoiceSystemPE-UI`, `npm install` y `ng serve` (ver su README).

La cadena de conexión queda en la máquina de cada desarrollador (user-secrets), nunca en el repo. La única migración `ModeloInicial` sirve para crear una base vacía; no conserva datos de una base anterior.

El registro usa `Prueba:CodigoPlan` y `Prueba:DuracionDias` desde configuración. El plan debe existir, estar activo, ser gratuito y tener un límite de comprobantes; ese límite se copia a la suscripción de prueba.

### Inicio de sesión (JWT)

Los tokens de acceso se firman con `Jwt:Clave`. En Development, si no está configurada, la API genera una
clave temporal al arrancar (las sesiones se cierran al reiniciarla). Para que duren entre reinicios, una
clave propia de al menos 32 caracteres, solo en tu máquina:

```bash
dotnet user-secrets set "Jwt:Clave" "<texto aleatorio de 64 caracteres>" --project InvoiceSystemPE.WebAPI
```

Fuera de Development la API no arranca sin `Jwt:Clave` (va en Key Vault o en variables de entorno).

`Sunat:Beta` (user-secrets) es opcional: solo es un respaldo para empresas en beta sin credenciales registradas. Lo normal es registrar en
"Certificado digital" el usuario `MODDATOS`, la clave `moddatos` y un certificado de prueba (.pfx), igual que hará
una empresa real con los suyos. Un certificado de prueba se crea en PowerShell (cambia el RUC):

```powershell
$ruc = "20123456789"
$cert = New-SelfSignedCertificate -Subject "CN=EMPRESA DE PRUEBA, SERIALNUMBER=$ruc" -KeyAlgorithm RSA -KeyLength 2048 -KeyExportPolicy Exportable -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears(1)
$clave = Read-Host "Contraseña del .pfx" -AsSecureString
Export-PfxCertificate -Cert $cert -FilePath "$HOME\Desktop\prueba-$ruc.pfx" -Password $clave
Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)"
```

| Endpoint | Qué hace |
|---|---|
| `POST /api/auth/registro` | Crea el usuario con su propia cuenta y período de prueba y envía un código de 6 dígitos para confirmar el correo; el inicio de sesión es una acción separada |
| `POST /api/auth/iniciar-sesion` | Correo y contraseña. Bloqueo progresivo: 5 intentos fallidos bloquean 15 min, luego 1 h y hasta 24 h. Cierra la sesión que el usuario tenga en otro navegador (sesión única). Con varias empresas responde sin empresa (`totalEmpresas` > 1) para que el usuario elija. **Con verificación en dos pasos responde 202** (`requiereSegundoFactor`, `desafio`, `expiraEl`) sin cookie ni token |
| `POST /api/auth/segundo-factor` | Segundo paso: desafío + código de 6 dígitos de la aplicación o un código de recuperación. Pocos intentos por desafío; los fallos suman al bloqueo progresivo. 401 `desafio-vencido` si venció |
| `POST /api/auth/renovar` | Nueva sesión con la cookie `isp_sesion` (rotación del token de refresco) |
| `POST /api/auth/cerrar-sesion` | Revoca la sesión de ese navegador y borra la cookie |
| `POST /api/auth/empresa` | Cambia la empresa activa (requiere token) |
| `POST /api/auth/recuperar-clave` | Responde 202 siempre; envía un enlace de un solo uso si hay proveedor de correo |
| `POST /api/auth/recuperar-clave/codigo` | Alternativa al enlace: código de 6 dígitos por correo (solo hash, vence y con intentos limitados). Responde 202 siempre |
| `POST /api/auth/restablecer-clave` · `/restablecer-clave/codigo` | Contraseña nueva con el token del enlace o con correo + código. Revoca todas las sesiones; no apaga la verificación en dos pasos |
| `POST /api/auth/cambiar-clave` | Cambia la contraseña (también la temporal) y cierra las sesiones de otros navegadores |
| `POST /api/auth/reenviar-confirmacion` · `/reenviar-confirmacion/codigo` | Otro enlace o un código de 6 dígitos para confirmar el correo. Responde 202 siempre |
| `POST /api/auth/confirmar-correo` · `/confirmar-correo/codigo` | Confirma el correo con el token del enlace o con correo + código. Con `Correo:RequiereConfirmacion`, iniciar sesión sin confirmar responde 403 `correo-sin-confirmar` |
| `POST /api/auth/segundo-factor/telefono` | Respaldo del segundo paso: un código al celular verificado (una vez por desafío; solo si hay proveedor) |
| `GET /api/empresas?buscar=&top=&pagina=` | Empresas del usuario, por RUC o razón social, paginadas (requiere token) |

**Sesión única y varias pestañas.** El token de acceso lleva la sesión (claim `sid`); `SesionActivaMiddleware`
responde 401 con `codigo = "sesion-reemplazada"` si esa sesión se cerró (por ejemplo, porque el usuario entró desde
otro navegador). `Sesion:SesionUnica = false` permite varias sesiones, pero cada una sigue verificándose y puede revocarse. Además, el frontend manda en cada llamada la empresa
que muestra la pantalla (`X-Empresa`); si no es la del token, `EmpresaActualMiddleware` responde 409 con
`codigo = "empresa-cambiada"` y no ejecuta nada.

Con sesión (token), y el permiso indicado en la empresa activa:

| Endpoint | Permiso | Qué hace |
|---|---|---|
| `GET` / `PUT /api/perfil` | — | Mi perfil: nombres, apellido paterno, apellido materno y teléfono |
| `GET /api/perfil/seguridad` | — | Centro de seguridad: correo confirmado, verificación en dos pasos, códigos disponibles y teléfono (verificación por mensaje o llamada) |
| `POST /api/perfil/seguridad/mfa/iniciar` · `/confirmar` | — | Activa la verificación en dos pasos (TOTP, Microsoft/Google Authenticator): QR generado en el servidor y primer código obligatorio; devuelve los códigos de recuperación una sola vez |
| `POST /api/perfil/seguridad/mfa/codigos-recuperacion` · `/desactivar` | — | Nuevos códigos (con un código TOTP) y desactivar (contraseña + código) |
| `POST /api/perfil/seguridad/telefono/codigo` · `/verificar` | — | Verifica el celular del perfil con un código (mensaje de texto, llamada o WhatsApp, según el proveedor) |
| `GET /api/perfil/seguridad/actividad` | — | Actividad reciente: inicios de sesión, intentos fallidos, bloqueos y cambios de seguridad |
| `POST /api/perfil/seguridad/reautenticar` | — | Confirma la identidad (contraseña + código si tiene dos pasos) y devuelve un token válido para acciones críticas por `SeguridadCuenta:MinutosReautenticacion` minutos |
| `POST /api/empresas` | — | Registra una empresa en la cuenta del usuario, que queda como administrador |
| `GET /api/empresas/actual` | — | Datos de la empresa activa |
| `PUT /api/empresas/actual` | `empresa.editar` | Edita la empresa activa (el RUC no cambia) |
| `GET /api/catalogos/ubigeos?buscar=` | — | Distritos por nombre o código (ubigeo INEI) |
| `GET /api/clientes?buscar=&incluirInactivos=&pagina=&tamano=` | `clientes.ver` | Clientes de la empresa activa |
| `POST` / `PUT /api/clientes`, `PUT /api/clientes/{id}/estado` | `clientes.editar` | Registrar, editar, activar o desactivar |
| `/api/seguridad/permisos`, `/perfiles`, `/usuarios` | `seguridad.administrar` | Perfiles con sus permisos y usuarios con acceso a la empresa. Quitar un acceso es una baja lógica (se conserva el historial) |
| `POST /api/seguridad/usuarios/{id}/restablecer-acceso` | `seguridad.administrar` | Contraseña temporal nueva para quien perdió su contraseña o su teléfono (solo cuentas que administra); desactiva su verificación en dos pasos y cierra sus sesiones |
| `POST /api/comprobantes/{id}/enviar-correo` | `comprobantes.emitir` | Envía al cliente el comprobante aceptado, con PDF y XML |
| `/api/guias-remision` (crear, listar, detalle, `enviar`, `xml`, `cdr`, `pdf`) | `comprobantes.emitir` / `comprobantes.ver` | Guías de remisión remitente y transportista. Contrato en `docs/GUIAS-REMISION.md` |
| `GET /api/comprobantes/descargas-masivas` | `comprobantes.ver` | ZIP con XML, CDR y PDF de un período (hasta 12 meses) |
| `GET /api/panel/ventas/exportar-sire` | `reportes.ver` | Archivo de reemplazo de la propuesta del RVIE (SIRE) del mes: TXT con el nombre y los 33 campos del Anexo 3 de la R.S. 112-2021/SUNAT |
| `/api/webhooks` (listar, `eventos`, crear, editar, `{id}/entregas`, `regenerar-secreto`, eliminar) | `empresa.editar` | Avisos firmados (`X-InvoiceSystem-Signature`, HMAC-SHA256) cuando cambia el estado de un comprobante o una guía |
| `POST /api/empresas/actual/salir` · `/desactivar` | — / `empresa.editar` | Salir de la empresa activa o desactivarla para todos, sin borrar historial (piden reautenticación) |

**Acciones críticas** (perfiles, dar, cambiar, quitar o restablecer accesos, API keys y credenciales SUNAT) llevan
`[RequiereReautenticacion]`: sin una confirmación reciente responden 403 `reautenticacion-requerida` (con
`requiereCodigo`) y el frontend pide la contraseña y repite la acción.

**Correos.** Cada operación tiene su plantilla (HTML y texto) en `Infrastructure/Correo/Plantillas`. Sección
`Correo`: `Transporte` (`Deshabilitado` por defecto; en Development `CarpetaLocal`, que guarda cada correo como `.eml`
en `%LOCALAPPDATA%/InvoiceSystemPE/correos` para revisarlo sin enviar nada), `Remitente`, `NombreRemitente`,
`UrlAplicacion`, `CorreoSoporte` y `EnviosPorHora`. El proveedor real llega en la Etapa 7.

**Confirmación del correo.** Al registrarse llega un código de 6 dígitos y, con `Correo:RequiereConfirmacion`, no se
puede iniciar sesión hasta confirmarlo (403 `correo-sin-confirmar`). En Development está activo y el código se lee en el
`.eml` de la carpeta local; en los demás ambientes se activa cuando exista el proveedor de correo (la API no arranca con
la opción activa y el correo deshabilitado).

**Envío real con Azure Communication Services** (`Correo:Transporte = Azure`): `Correo:Remitente` debe ser una dirección
del dominio verificado en el recurso (por ejemplo `no-responder@notificaciones.ziaron.com`) y se configura una de dos:

- `Correo:Azure:Endpoint` (no es secreto): entra con la identidad de Azure (identidad administrada en Azure; en local,
  tu sesión de `az login` o Visual Studio, con el rol *Communication and Email Service Owner* o equivalente).
- `Correo:Azure:CadenaConexion` (SECRETA, solo User Secrets o Key Vault): `dotnet user-secrets set
  "Correo:Azure:CadenaConexion" "<cadena>" --project InvoiceSystemPE.WebAPI` (y lo mismo en el Worker).

Si el envío falla al crear la cuenta, la cuenta se crea igual y el código se pide otra vez desde la pantalla de
confirmación.

Todo endpoint exige sesión salvo los marcados con `[AllowAnonymous]` (registro, inicio y cierre de sesión, renovar,
recuperar contraseña y `/api/health` con `/ready` y `/external`): es la política por defecto de la API, así un controlador nuevo no queda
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
Detalle, configuración y pasos de prueba: `docs/EMISION-SUNAT.md`.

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
| 2. Infrastructure Layer | `InvoiceSystemPE.Infrastructure` | EF Core + SQL Server, repositorios, almacenamiento, secretos cifrados, correo |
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

39 tablas en cuatro grupos (detalle en `docs/MODELO-DATOS.md`):

- **Plataforma:** Plan, PlanBeneficio, Cuenta, Suscripcion, Usuario, CuentaUsuario, Perfil, PerfilPermiso,
  TokenRefresco, ApiKey, Auditoria, CodigoRecuperacionMfa, DesafioMfa y CodigoVerificacion (seguridad de cuenta).
- **Empresa:** Empresa, EmpresaCredencial, EmpresaUsuario, Serie, Cliente, Producto, Webhook y WebhookEntrega.
- **Catálogos SUNAT (globales):** Catalogo, CatalogoItem, ProductoSunat, Ubigeo.
- **Emisión:** Comprobante, ComprobanteItem, ComprobanteCuota, ComprobanteAnticipo, EnlaceCompartirComprobante,
  ResumenDiario y su detalle, ComunicacionBaja y su detalle, EnvioSunat, GuiaRemision, GuiaRemisionItem y
  GuiaRemisionDocumento.

Puntos clave: claves identity e `IdPublico` (Guid) para la API; aislamiento automático por empresa;
certificados y claves SOL solo cifrados (tabla `Secreto`, con Data Protection); los comprobantes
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

## Base de datos en Azure (sin contraseña)

En Azure, la API, el Worker y el job de migraciones entran a Azure SQL con su **identidad administrada**: la cadena de
conexión no lleva usuario ni contraseña. Se configura como variable de entorno del contenedor
(`ConnectionStrings__Default`):

```
Server=tcp:sql-zrn-dev.database.windows.net,1433;Database=sqldb-zrn-isp-dev;Authentication=Active Directory Default;
User Id=<clientId de la identidad>;Encrypt=True;Connect Timeout=60;ConnectRetryCount=3;ConnectRetryInterval=10
```

- `Active Directory Default` usa la identidad administrada en Azure; en tu PC, la cuenta con la que iniciaste sesión en
  Visual Studio o en `az login`. `User Id` indica cuál identidad usar cuando el contenedor tiene una asignada por el
  usuario (`id-zrn-isp-<amb>`).
- Requiere el paquete `Microsoft.Data.SqlClient.Extensions.Azure` (desde SqlClient 7 la autenticación de Entra va
  aparte); una prueba comprueba que esté.
- `Connect Timeout=60` y los reintentos de conexión cubren la base *serverless* que despierta tras pausarse (puede
  tardar cerca de un minuto). No se usa `EnableRetryOnFailure` de EF Core: los repositorios abren transacciones
  propias, que esa estrategia no admite sin reescribirlos.
- En local nada cambia: sigues con tu SQL Server y tu cadena actual en user-secrets.

Los archivos (XML, CDR, PDF, logos y vouchers) van en **Blob Storage**, también con la identidad administrada y con la
misma ruta relativa que en disco:

```
Almacenamiento__Proveedor=Blob
Almacenamiento__UrlCuenta=https://stzrnispdev.blob.core.windows.net
Almacenamiento__Contenedor=documentos
AZURE_CLIENT_ID=<clientId de la identidad>   # cuál identidad usar (también para Key Vault y Data Protection)
```

La identidad necesita el rol **Storage Blob Data Contributor** sobre la cuenta. En local sigue la carpeta de siempre
(`Almacenamiento:Proveedor = Local`); fuera de Development, la carpeta local exige `RutaLocal` explícita, porque un
contenedor pierde su disco al reiniciarse: sin ella, la aplicación no arranca.

Permisos dentro de la base (los ejecuta un administrador de Entra del servidor, una vez por ambiente):

```sql
-- API y Worker: leer y escribir datos.
CREATE USER [id-zrn-isp-dev] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [id-zrn-isp-dev];
ALTER ROLE db_datawriter ADD MEMBER [id-zrn-isp-dev];

-- Job de migraciones: además, cambiar el esquema.
CREATE USER [id-zrn-isp-migrar-dev] FROM EXTERNAL PROVIDER;
ALTER ROLE db_ddladmin ADD MEMBER [id-zrn-isp-migrar-dev];
ALTER ROLE db_datareader ADD MEMBER [id-zrn-isp-migrar-dev];
ALTER ROLE db_datawriter ADD MEMBER [id-zrn-isp-migrar-dev];
```

## Imágenes de contenedor

En Azure (Container Apps) la aplicación corre en tres imágenes, una por Dockerfile de `docker/`. Se construyen desde la
raíz del repositorio; en la PC no hace falta Docker (se sigue con Visual Studio), las construye el flujo de GitHub.

| Dockerfile | Imagen | Qué es |
|---|---|---|
| `docker/api.Dockerfile` | `crzrn.azurecr.io/isp/api` | La API, en http 8080 (el HTTPS lo pone el ingreso de Azure) |
| `docker/worker.Dockerfile` | `crzrn.azurecr.io/isp/worker` | El Worker, sin puertos |
| `docker/migraciones.Dockerfile` | `crzrn.azurecr.io/isp/migraciones` | Job que aplica las migraciones que faltan antes de cada despliegue |

```bash
docker build -f docker/api.Dockerfile --build-arg VERSION=0.9.0 -t crzrn.azurecr.io/isp/api:0.9.0 .
```

- `VERSION` es la que calcula el flujo a partir de la etiqueta de Git: la imagen no lleva `.git`, así que MinVer la
  recibe ya calculada (sin `VERSION`, sale `0.0.0-local`).
- Las imágenes corren con el usuario sin privilegios de .NET, no como root, y no llevan pruebas, documentación ni
  herramientas (`.dockerignore`).
- El job de migraciones es un ejecutable (bundle de EF Core) que solo necesita `ConnectionStrings__Default`: el
  contexto lo crea `AppDbContextDesignTimeFactory`, sin arrancar la API. Esa misma clase usan `dotnet ef` y la consola del
  Administrador de paquetes en la PC (con la cadena de los user-secrets de la API).

## Reglas de desarrollo, ramas y versiones

Este repositorio sigue los estándares de ZIARON, comunes a todos los productos:

- [Reglas de desarrollo](https://github.com/ZIARON-Technologies/ziaron-foundation/blob/main/07-engineering/README.md) (generales, .NET y SQL) y [peer review](https://github.com/ZIARON-Technologies/ziaron-foundation/blob/main/07-engineering/PEER-REVIEW.md): todo PR se revisa
  contra ellas antes de integrarse. Las reglas propias de este producto están en
  [`docs/REGLAS-DESARROLLO.md`](docs/REGLAS-DESARROLLO.md).
- [Flujo de Git](https://github.com/ZIARON-Technologies/ziaron-foundation/blob/main/07-engineering/FLUJO-GIT.md): `feature/*`, `fix/*` y demás salen de `develop`; `hotfix/*` sale de `main`;
  `develop` → dev, `main` → test y producción con aprobación; versión semántica con etiqueta en `main`.
- **Versión:** no se escribe en los `.csproj`. MinVer la calcula al compilar a partir de la última etiqueta `vX.Y.Z`
  (fuera de `main` sale como preliminar, por ejemplo `0.9.1-alpha.0.3`; sin etiquetas todavía, `0.0.0-alpha.0.N`), y
  `/api/health` la informa.
- **Salud:** `/api/health` indica que la API responde; `/api/health/ready` comprueba además sus dependencias (la base de
  datos y el almacenamiento de archivos) y responde 503 si alguna no responde, con el detalle en `metadata`. El despliegue solo envía tráfico a
  una versión nueva cuando `/ready` responde 200.
  `/api/health/external` (por ahora sin sesión; más adelante, solo personal de plataforma) informa si responden SUNAT,
  las pasarelas, el correo y la consulta de RUC/DNI; es informativo, no decide el tráfico, y se reutiliza un minuto.
- `main` y `develop` están protegidas: todo cambio entra por **pull request**, y cada PR ejecuta el CI
  (`.github/workflows/ci.yml`): compilación + pruebas.

## Seguridad

- Nunca se suben secretos: cadenas de conexión con contraseña, claves JWT, certificados `.pfx`,
  usuarios o claves SOL, API keys. En local, `dotnet user-secrets`; en Azure, Key Vault.
- Los certificados y claves SOL de cada empresa cliente se guardan cifrados con Data Protection (tabla `Secreto`;
  las llaves de cifrado van fuera de la base) o, con `Secretos:Almacen = KeyVault`, en Key Vault.
- Toda consulta a datos de una empresa se filtra por la empresa activa.

---

Desarrollado por ZIARON Technologies.