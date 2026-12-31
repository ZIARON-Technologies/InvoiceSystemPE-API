# Seguridad de la API

Protecciones de la API que no dependen de la lógica de negocio. Revisión y hallazgos de origen: auditoría del
20 nov 2026. Lo que depende de Azure (Key Vault, Blob, proxy real) se configura al
desplegar; aquí está qué poner en cada sección.

## Cabeceras de respuesta

`CabecerasSeguridadMiddleware` (primer middleware del pipeline) agrega a toda respuesta:

| Cabecera | Valor | Para qué |
|---|---|---|
| `X-Content-Type-Options` | `nosniff` | El navegador no adivina el tipo de un archivo descargado. |
| `X-Frame-Options` | `DENY` | Nadie puede incrustar la API en un marco. |
| `Referrer-Policy` | `no-referrer` | No se filtran rutas ni datos en el referer. |
| `Permissions-Policy` | sin cámara, micrófono, ubicación, pagos, USB | La API nunca los necesita. |
| `Cross-Origin-Opener-Policy` | `same-origin` | Aísla la ventana. |
| `Content-Security-Policy` (solo `/api`) | `default-src 'none'; frame-ancestors 'none'; …` | Una respuesta JSON nunca carga ni ejecuta nada. |
| `Cross-Origin-Resource-Policy` (solo `/api`) | `same-origin` | Otros sitios no pueden leer las respuestas como recurso. |
| `Cache-Control` (solo `/api`, si el endpoint no puso otro) | `no-store` | Tokens y datos de la empresa no quedan en cachés. |

Además: sin cabecera `Server` (`AddServerHeader = false`) y `Strict-Transport-Security` de un año con subdominios
fuera de Development (`UseHsts`). Swagger (solo en Development) queda sin la CSP de la API para que su página cargue.

## CORS y cookie de sesión

- CORS solo para `Cors:AllowedOrigins`, métodos `GET POST PUT PATCH DELETE` y cabeceras `Authorization`,
  `Content-Type`, `Accept` y `X-Empresa` (las que usa el frontend). Expone `Content-Disposition` (nombre de descargas).
- La cookie `isp_sesion` es `HttpOnly`, `Secure`, `SameSite=Strict` y solo viaja a `/api/auth`.
- `[OrigenConfiable]` en `AuthController`: si el navegador dice que la petición viene de otro sitio
  (`Sec-Fetch-Site: cross-site` u `Origin` que no es la API ni un origen permitido), responde 403
  `origen-no-permitido` sin ejecutar nada. Clientes que no son navegadores no se ven afectados.

## Llamadas salientes (SSRF)

Toda URL que configure un usuario (hoy, los webhooks) se valida con `DireccionesRed.EsHostPublico` al guardarla y
se llama con `IEnvioWebhooks`: el `ConnectCallback` resuelve el DNS y rechaza IP privadas, de loopback, link-local
(169.254.169.254, metadatos de la nube), CGNAT, reservadas y sus equivalentes IPv6 en el momento de conectar (cubre el
cambio de DNS después de validar). Sin redirecciones, sin proxy del sistema, con tiempo límite y respuesta truncada.
**Regla:** cualquier llamada nueva a una URL que no sea fija de la configuración usa esta misma protección.

## Tamaño de las solicitudes

- Kestrel acepta como máximo 1 MB por solicitud (`Kestrel:Limits:MaxRequestBodySize`). Una factura con el máximo de
  ítems (`Emision:MaximoItems` = 500) entra con holgura.
- `PUT api/configuracion/certificado`: `[RequestSizeLimit]` de 256 KB y el `.pfx` hasta 100 KB
  (`CredencialesEmpresaService.BytesMaximosCertificado`), con un mensaje claro si se supera.
- Un endpoint que necesite más (por ejemplo, una carga masiva futura) sube su propio límite con `[RequestSizeLimit]`,
  nunca el global.

## Proxy inverso (sección `ProxyInverso`)

Apagado por defecto. Detrás de Front Door, Application Gateway o nginx se enciende para que la IP real del cliente
(límites de peticiones, auditoría, avisos de "navegador nuevo") y el esquema vengan de `X-Forwarded-For` /
`X-Forwarded-Proto`:

```json
"ProxyInverso": { "Habilitado": true, "Proxies": ["10.0.0.4"], "Redes": ["10.0.1.0/24"], "LimiteSaltos": 1 }
```

Sin `Proxies` ni `Redes` la API no arranca (cualquiera podría falsear su IP). `ConfiarEnCualquierOrigen` solo si la
API no se puede alcanzar sin pasar por el proxy (por ejemplo, App Service con restricción de acceso al Front Door).

## Llaves de Data Protection (sección `ProteccionDatos`)

Cifran la semilla de la verificación en dos pasos y otros datos protegidos. La API y el Worker usan
`AddProteccionDatos` con el mismo `NombreAplicacion` y deben compartir las llaves:

| Entorno | Configuración |
|---|---|
| Development | Nada: llaves en el perfil del usuario de Windows. |
| Servidor propio | `ProteccionDatos:CarpetaLlaves` con una carpeta fuera del repositorio, con permisos solo para la aplicación. |
| Azure | `ProteccionDatos:UrlBlobLlaves` (blob, p. ej. `https://<cuenta>.blob.core.windows.net/llaves/keys.xml`) y `ProteccionDatos:UrlLlaveKeyVault` (llave de Key Vault que las cifra), con identidad administrada (`DefaultAzureCredential`). |

Fuera de Development, sin ninguna de las dos, la API y el Worker no arrancan: perder las llaves deja inservibles los
MFA activos. Las URL no son secretos, pero van en la configuración del entorno, no en el repositorio.

## Integración continua

El CI falla si algún paquete NuGet (directo o transitivo) tiene una vulnerabilidad conocida
(`dotnet list package --vulnerable --include-transitive`). Dependabot (`.github/dependabot.yml`) propone cada semana las
actualizaciones de NuGet y de las acciones de GitHub, siempre hacia `develop`.

## Permisos y perfiles

Cada endpoint pide su permiso con `[RequierePermiso]` (basta uno de los que lista; varios atributos se exigen todos). Los permisos viajan en el JWT, así que un cambio se aplica al renovar la sesión.

| Módulo | Permisos |
|---|---|
| Ventas | `comprobantes.ver`, `comprobantes.emitir` (facturas y boletas), `notas.emitir`, `comprobantes.anular` |
| Guías de remisión | `guias.ver`, `guias.emitir` |
| Catálogos | `clientes.ver`, `clientes.editar`, `productos.ver`, `productos.editar` |
| Reportes | `reportes.ver` |
| Configuración | `empresa.editar`, `empresa.credenciales` (certificado y clave SOL), `integraciones.administrar` (API keys y webhooks) |
| Seguridad | `seguridad.administrar`, `auditoria.ver` |

- Una nota de crédito que anula la venta completa (motivos 01, 02 y 06) pide además `comprobantes.anular` (`PermisosEmision`).
- Perfiles predefinidos de cada cuenta: Administrador (todo, no se edita), Vendedor, Supervisor, Contador y Solo lectura (`Permisos.Predefinidos`).
- Al iniciar, `PerfilesInitializer` actualiza las cuentas que aún no tienen el perfil Contador: agrega a cada perfil los permisos nuevos equivalentes a los que ya tenía (`Permisos.Equivalencias`, nadie pierde acceso), renombra el perfil predefinido Emisor a Vendedor y crea los perfiles que falten. Es idempotente y no requiere migración.
- La sesión indica `esPropietario` y `configuracionCompleta`: el frontend muestra el plan solo al propietario y oculta el inicio guiado cuando la empresa ya tiene serie y credenciales.
- Usuario nuevo: si hay proveedor de correo, recibe una invitación con enlace de un solo uso (el mismo token y pantalla de restablecer contraseña; el token va en el fragmento `#token=`, no en la query). Sin proveedor de correo se mantiene la contraseña temporal que se muestra una sola vez. A un usuario que ya existía se le avisa por correo que tiene acceso a la empresa.