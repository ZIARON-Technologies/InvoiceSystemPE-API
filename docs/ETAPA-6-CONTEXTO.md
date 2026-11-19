# Etapa 6 — Correo, demo, despliegue y seguridad operativa

Última actualización: 19 nov 2026. **Cerrada en lo funcional** (las 8 prioridades de `PENDIENTES.md`, hechas en
local). El envío real de correos pasa a la **Etapa 7**; proveedores e infraestructura, a la última instancia.

## Objetivo

Dejar la aplicación preparada para operar con seguridad fuera del equipo de desarrollo: cuentas verificables,
recuperación de acceso, entrega de comprobantes, demo aislada y despliegue reproducible. La etapa no debe exponer
secretos, mezclar datos de una demo con empresas reales ni habilitar una integración externa sin credenciales y
presupuesto aprobados.

## Estado al inicio

- Las etapas 0 a 5 están integradas en `develop`; esta rama nace de `develop`.
- Ya existe `Correo:RequiereConfirmacion` en configuración, en `false`, y `Usuario.CorreoConfirmado`.
- La pantalla de recuperación informa correctamente que el proveedor de correo aún no está activo; el endpoint no
  revela si un correo existe.
- Los XML, CDR y PDF se almacenan localmente detrás de `IAlmacenamientoArchivos`; existe una abstracción para Key
  Vault, pero no debe probarse con secretos reales hasta disponer de un entorno Azure.
- Las pruebas funcionales integrales de etapas 3 a 5 y las pruebas SUNAT beta se ejecutarán al cierre global del
  producto, por decisión de Wilmer. No bloquean el avance de esta etapa.

## Orden de trabajo aprobado

1. **Fundamentos sin costo ni credenciales.** Completar los contratos, validaciones, tokens de un solo uso con hash,
   límites, pantallas y documentación. Deben poder compilarse y probarse localmente sin enviar correos ni conectarse
   a Azure.
2. **Seguridad verificable localmente.** Revisar aislamiento multiempresa, no exponer secretos en respuestas/logs,
   validación de URLs de retorno y límites de los flujos anónimos. Mantener las opciones de despliegue solo en
   configuración, nunca hardcodeadas.
3. **Funcionalidades completas antes que infraestructura (decisión de Wilmer, 19 nov 2026).** Todo lo funcional se
   termina en código (API, UI, pruebas y documentación) con las implementaciones deshabilitadas o locales; el orden
   está en `PENDIENTES.md`, sección "Orden de prioridad". Conectar un proveedor después debe ser solo su adaptador y
   su configuración.
4. **Última instancia, cuando Wilmer tenga cuenta, presupuesto y credenciales:** elegir proveedor de correo y de
   verificación por teléfono, configurar el dominio emisor, Azure (staging y producción), Blob Storage, Key Vault,
   llaves de Data Protection, Application Insights, alertas de presupuesto, GitHub Actions y, al final, el pase a
   producción.
5. **Al final del producto:** ejecutar en conjunto pruebas manuales, visuales, SQL Server, Key Vault y SUNAT beta
   para todos los documentos. Documentar resultados, capturas e incidencias antes de producción.

## Alcance técnico

### Correo y acceso

- Confirmación de correo opcional mediante `Correo:RequiereConfirmacion`. Si está en `false`, registrar no bloquea el
  acceso; si está en `true`, solo se activa después de consumir un enlace de un solo uso.
- Recuperación de contraseña que siempre responde de forma neutra, guarda únicamente el hash del token, expira y
  revoca todas las sesiones tras cambiar la clave.
- Endpoints internos: `POST /api/auth/confirmar-correo` y `POST /api/auth/restablecer-clave`. El token viaja en el
  fragmento del enlace (`#token=...`), que el navegador no envía al servidor ni al proxy como parte de la URL; la UI
  lo manda solo en el cuerpo de la solicitud HTTPS.
- Plantillas para confirmación, recuperación, comprobante emitido y alertas. Las credenciales del proveedor quedan
  exclusivamente en User Secrets (local) o Key Vault/variables de entorno (nube).

Para crear el modelo local completo desde cero se ejecutará, cuando Wilmer revise este bloque:

```powershell
dotnet ef database update --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI
```

La única migración es `ModeloInicial`. No activar `Correo:RequiereConfirmacion` hasta configurar un proveedor que
entregue los enlaces; de lo contrario una cuenta nueva no tendría cómo confirmar su correo.

### Demo y aislamiento

- La demo es una cuenta y empresa ficticias **por visitante**, separadas de clientes, sin credenciales SOL reales y sin
  API pública (ver "Demo" más abajo). Se publica con el staging.
- Su ruta pública no aceptará identificadores de empresa arbitrarios. No se podrá reutilizar una cookie, API key ni
  archivo de demo en una cuenta real.

### Despliegue seguro

- App Service aloja API y Worker; Azure SQL, Blob Storage y Key Vault son recursos distintos por ambiente.
- Application Insights recopila telemetría sin tokens, cookies, claves SOL, PFX ni contenido de comprobantes.
- Detrás de un proxy se habilitarán cabeceras reenviadas únicamente para proxies configurados de confianza; habilitarlas
  para cualquier origen permitiría falsear la IP y evadir límites.
- Azure SQL requiere restauración a un punto en el tiempo; Blob Storage requiere borrado suave/versionado. La
  periodicidad, retención y prueba de restauración se documentarán antes de producción.

## Información necesaria para el bloque final externo

1. Suscripción Azure, grupo de recursos, región y tope/alertas de presupuesto.
2. Dominio corporativo y proveedor de correo elegido (Azure Communication Services, SendGrid, Resend o SMTP de
   Google Workspace), sin compartir aquí sus claves.
3. Nombres de dominio de staging y producción, más el repositorio/identidad autorizada para despliegue.
4. Política de copias: RPO/RTO y tiempo de conservación, confirmados con contador por los comprobantes electrónicos.

## Criterio de cierre de código

- Los flujos locales no envían secretos a logs, respuestas ni al navegador.
- Cuenta, empresa, demo y archivos permanecen aislados por sus relaciones de cuenta/empresa.
- El proveedor de correo y Azure son reemplazables por configuración e interfaces, sin URLs o claves incrustadas.
- API y UI compilan sin advertencias; las pruebas automatizadas disponibles quedan verdes.
- Las pruebas externas y beta conservan su condición explícita de diferidas hasta el cierre global.

## Validación local realizada

- 18 nov 2026: `dotnet test InvoiceSystemPE.sln -c Release` correcto: 209 pruebas unitarias y 53 de integración, incluida la cuota, la no enumeración del endpoint anónimo de recuperación y el bloqueo progresivo de acceso.
- 18 nov 2026: `npm test -- --watch=false` correcto: 66 pruebas de UI; `npm run build` correcto.
- 19 nov 2026 (verificación en dos pasos y recuperación por código): `dotnet build` sin advertencias; 227 pruebas
  unitarias (incluye vectores RFC 6238, no reutilización, códigos de recuperación, configuración, desafío, bloqueo
  y código por correo) y 54 de integración (flujo MFA completo por HTTP); `ModeloInicial` regenerada con el mismo
  nombre y sin cambios pendientes; UI: 68 pruebas y `ng build` correctos, capturas en claro, oscuro y 320 px sin
  scroll horizontal (con la API simulada: falta probar contra la API y una aplicación autenticadora reales).
- 18 nov 2026: `dotnet ef migrations has-pending-model-changes` confirmó que `ModeloInicial` deja el modelo de EF Core sin cambios pendientes.
- Al recrear la base local, queda pendiente aplicar la única migración `ModeloInicial` antes de revisar estos flujos.

## Cierre funcional (19 nov 2026)

Las 8 prioridades de Wilmer quedaron hechas en local. Resumen técnico:

### Correo con plantillas (J2) y límites (K3)

- `IServicioCorreo.EnviarAsync(MensajeCorreo)`: un `record` por operación en `Domain/Correo` (`CorreoConfirmacion`,
  `CorreoRestablecimientoClave`, `CorreoCodigo`, `CorreoAvisoSeguridad`, `CorreoComprobante`, `CorreoAlerta`).
  Agregar un correo nuevo = un `record` + su plantilla; la interfaz no cambia.
- `Infrastructure/Correo`: `PlantillasCorreo` arma asunto, HTML y texto desde `Plantillas/*.html|txt` (recursos
  incrustados; diseño común `base`; `{{campo}}` se escapa; la firma de la empresa sale de `Directory.Build.props`).
  `IEnvioCorreo` es el medio: `EnvioCorreoDeshabilitado` (por defecto) o `EnvioCorreoCarpetaLocal` (solo Development:
  guarda `.eml` en `Correo:CarpetaLocal`, por defecto `%LOCALAPPDATA%/InvoiceSystemPE/correos`). El proveedor real de
  la Etapa 7 será otra implementación de `IEnvioCorreo`.
- Configuración no secreta (`Correo`): `Transporte`, `Remitente`, `NombreRemitente`, `UrlAplicacion`, `CorreoSoporte`,
  rutas de las pantallas y `EnviosPorHora` (correos por cuenta y hora, además del límite por IP).
- Confirmar el correo con código: `POST api/auth/reenviar-confirmacion/codigo` y `api/auth/confirmar-correo/codigo`.
  Iniciar sesión sin confirmar (con `RequiereConfirmacion`) responde 403 `correo-sin-confirmar`.

### Reautenticación, avisos, auditoría y soporte (K5)

- `[RequiereReautenticacion]` (WebAPI/Seguridad): exige que el token lleve el claim `reauth` de hace menos de
  `SeguridadCuenta:MinutosReautenticacion` minutos; si no, 403 `reautenticacion-requerida` con `requiereCodigo`.
  Está en perfiles, usuarios (dar, cambiar, quitar y restablecer acceso), API keys y credenciales SUNAT.
  `POST api/perfil/seguridad/reautenticar` (contraseña + código si tiene dos pasos) devuelve el token marcado; los
  fallos cuentan para el bloqueo progresivo. La UI lo resuelve sola con una ventana global y repite la acción.
- `IAvisosSeguridad`: audita y avisa por correo (navegador nuevo, cuenta bloqueada, contraseña cambiada o
  restablecida, verificación activada o desactivada, códigos nuevos, celular verificado, correo confirmado).
- `IRegistroAuditoria` (tabla `Auditoria`, acciones en `Common/Seguridad/AccionesAuditoria`): eventos de cuenta
  (`cuenta.*`) y de administración de la empresa; sin secretos. `GET api/perfil/seguridad/actividad` los muestra
  en "Actividad reciente" (Mi perfil).
- Soporte: `docs/SOPORTE-RECUPERACION.md` (verificación de identidad y comando de consola
  `soporte restablecer-acceso`).

### Accesos (E9, E14)

- Restablecer acceso: `POST api/seguridad/usuarios/{id}/restablecer-acceso` → contraseña temporal nueva (una vez),
  verificación en dos pasos desactivada y sesiones cerradas; solo para cuentas que pertenecen a la cuenta que
  administra (`PuedeRestablecer`).
- Quitar acceso = baja lógica (`EmpresaUsuario.BajaEl`); volver a darlo reactiva el registro.

### Celular como respaldo (K4)

- `Telefonos.AE164` normaliza el celular (Perú por defecto; con `+`, internacional). Verificar:
  `perfil/seguridad/telefono/codigo` y `/verificar`. Verificado, aparece como respaldo en el segundo paso
  (`auth/segundo-factor/telefono`, un envío por desafío). Sin proveedor no se ofrece nada.

### Demo (J3)

- `GET/POST api/auth/demo`, apagada por defecto (`Demo:Habilitada`; encendida solo en `appsettings.Development.json`).
  Cada visitante recibe su propia cuenta `EsDemo` (correo `demo-…@demo.invalid`, sin contraseña utilizable) con una
  empresa ficticia en beta, series, productos y un cliente. Vence a las `Demo:HorasVigencia` horas
  (`Cuenta.DemoExpira`); `DemosVencidasJob` y cada demo nueva desactivan las vencidas y cierran sus sesiones.
- `[NoDisponibleEnDemo]` (403 `no-disponible-en-demo`): API keys, credenciales SUNAT, dar o restablecer accesos,
  registrar empresas y enviar comprobantes por correo. Pendiente: borrar físicamente los datos vencidos.

### Comprobante por correo y alertas

- `POST api/comprobantes/{id}/enviar-correo`: solo aceptados por SUNAT, con PDF y XML; sin correo usa el del cliente.
- `AlertasCorreoJob` (Worker): certificado digital por vencer a 30, 7 y 1 día y el mismo día, a los administradores,
  una vez por día (queda en la auditoría).

### Validación local del cierre (19 nov 2026)

- API: `dotnet build` sin advertencias; 252 pruebas unitarias y 61 de integración correctas (confirmación por código,
  límite por cuenta, reautenticación, avisos, actividad, celular, demo, plantillas, alertas, restablecer y quitar
  acceso). `ModeloInicial` regenerada con el mismo nombre y fecha (`DemoExpira`, `EnviosCorreo`,
  `EnviosCorreoDesde`, `CodigoTelefonoEnviado`, `BajaEl`); `has-pending-model-changes` sin cambios. El Worker arranca
  en Development.
- UI: 73 pruebas y `ng build` correctos (dentro del presupuesto); capturas en claro, oscuro y 320 px sin scroll
  horizontal, con la API simulada.

## Continuación funcional prioritaria (histórico)

La infraestructura se mantiene diferida. Antes de Azure, despliegues o producción, el siguiente bloque funcional debe
completar la protección opcional de cuentas. **Avance al 19 nov 2026:** los puntos 1 y 2 están hechos en local; del 3,
la recuperación por código (falta la confirmación de correo por código); del 4, el contrato y la implementación
deshabilitada (falta el proveedor); el 5 sigue pendiente. Detalle en la sección siguiente y en `PENDIENTES.md` (K).

1. MFA TOTP compatible con Microsoft Authenticator, Google Authenticator y cualquier aplicación RFC 6238: pantalla
   de QR, confirmación del primer código, desafío después de la contraseña y códigos de recuperación de un solo uso.
2. Centro de seguridad opcional en la configuración guiada y en Mi perfil: informar correo confirmado, MFA activo,
   códigos de recuperación y, cuando exista proveedor, teléfono verificado. Nunca obligar al usuario a activarlo.
3. Confirmación y recuperación por código de correo como alternativa al enlace; ambos valores deben expirar, limitar
   intentos y persistirse solo como hash.
4. Verificación por teléfono (SMS, llamada o WhatsApp) exclusivamente como respaldo mediante un adaptador de proveedor (por ejemplo, Twilio Verify), con credenciales
   solo en User Secrets/Key Vault. Nunca como único factor debido al riesgo de SIM swapping.
5. Notificaciones de seguridad, reautenticación para cambios críticos y bitácora sin secretos ni datos personales
   completos.

### Verificación en dos pasos y recuperación por código (hecho en local, 19 nov 2026)

- **Activar** (`/api/perfil/seguridad/mfa/iniciar` → `/confirmar`): la API genera una semilla de 160 bits, la guarda
  cifrada como *pendiente* (vence en `Mfa:MinutosConfiguracion`) y devuelve la URI `otpauth://`, el QR en PNG (QRCoder,
  en el servidor: la semilla nunca sale hacia un servicio externo) y la clave en grupos de cuatro. Solo con un primer
  código válido se activa y se entregan `Mfa:CantidadCodigosRecuperacion` códigos (se muestran una vez; se guarda su
  SHA-256).
- **Iniciar sesión:** con la contraseña correcta y MFA activo se crea un `DesafioMfa` (`Mfa:MinutosDesafio`,
  `Mfa:IntentosDesafio`) y se responde 202 sin cookie ni token. `POST /api/auth/segundo-factor` acepta el TOTP (±30 s,
  nunca el mismo intervalo dos veces) o un código de recuperación; cada fallo consume un intento del desafío y suma
  al bloqueo progresivo. Recién entonces se reinician los contadores y se abre la sesión.
- **Regenerar** códigos exige un TOTP; **desactivar** exige la contraseña y un TOTP o código de recuperación, y borra
  la semilla y los códigos.
- **Recuperar la contraseña por código:** 6 dígitos por correo, guardados con PBKDF2, vencimiento e intentos de
  `Correo:MinutosVigenciaCodigo` / `Correo:IntentosCodigo`; mensaje neutro exista o no la cuenta. Cambiar la contraseña
  revoca todas las sesiones y **mantiene** MFA (quien recupera la clave aún necesita su segundo factor).
- **Verificación por teléfono:** `IServicioVerificacion` (canales `CanalVerificacion`: SMS, llamada y WhatsApp) con
  `VerificacionDeshabilitada`; sin proveedor no se envía nada. Nombre neutral a pedido de Wilmer (19 nov 2026), para
  cambiar de canal o proveedor sin renombrar. Será solo
  respaldo, nunca el único factor.
- Todos los valores son configuración no secreta (`appsettings.json`, secciones `Mfa` y `Correo`); no hay URLs,
  claves ni correos de proveedor en el código.

### Estado del modelo base

El 18 nov 2026 se reemplazó el historial local de migraciones, por autorización de Wilmer y al no existir datos de
negocio que conservar. Ahora existe únicamente `ModeloInicial`, que incluye el modelo completo vigente, la política
de bloqueo progresivo y las tablas de seguridad de cuenta. El 19 nov 2026 se regeneró con el mismo nombre y fecha
(`20261119042036_ModeloInicial`) para sumar `CodigoVerificacion` y `Usuario.TelefonoVerificado` (32 tablas), y otra
vez el mismo día, con el mismo nombre y fecha, para el cierre funcional (`Cuenta.DemoExpira`, `Usuario.EnviosCorreo`
y `EnviosCorreoDesde`, `DesafioMfa.CodigoTelefonoEnviado`, `EmpresaUsuario.BajaEl`): hay que recrear la base local
desde cero.

Para recrear la base local: borrar la base de datos de desarrollo y ejecutar:

```powershell
dotnet ef database update --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI
```