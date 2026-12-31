# Suscripciones y cobros: referencia

Contratos, reglas de seguridad y estado de los medios de pago. El modelo comercial está en `MODELO-COMERCIAL.md`;
lo pendiente y las decisiones abiertas, en `PENDIENTES.md`. Nada de lo implementado autoriza cobros reales: las
pasarelas están apagadas por configuración hasta validarlas con el proveedor.

## Principios

- La API decide: el navegador nunca confirma un pago ni activa un plan. Un período se aplica solo tras verificar el
  pago con el proveedor (consulta del servidor o notificación firmada) o tras la revisión de una transferencia por otro
  operador.
- Todo intento de cobro se reserva antes de llamar al proveedor (bloqueo por cuenta). Un resultado desconocido nunca
  se reenvía: se concilia con la referencia del proveedor o se cierra por procedimiento administrativo.
- Órdenes idempotentes (`idempotencyKey`); el importe que vio el titular viaja en la orden y se revalida (precio,
  plan, cupón, titular) bajo el bloqueo antes de cobrar.
- Devolución total, disputa o reversión bloquean el período afectado (y los que dependan de su crédito) para revisión;
  no se levanta solo. Un operador con `platform.payments.resolve` y reautenticación lo levanta con
  `POST /api/platform/panel/accounts/{accountId}/reinstate` (motivo obligatorio, auditado), solo cuando todas las
  incidencias de la cuenta ya se revisaron; se rehabilitan los períodos que aún no terminan.
- Renovación manual: la orden de cambio "al finalizar" con el mismo plan es la renovación (el nuevo período empieza
  cuando termina el actual). El Worker avisa por correo a los propietarios 7, 3 y 1 día antes y el mismo día
  (`alert.renewal-Nd` en la auditoría, una vez por día), salvo que ya exista un período siguiente; el panel y la
  pantalla del plan muestran el mismo aviso. No cobra ni renueva nada por sí solo.
- Reservas de cupón: el Worker libera cada hora las reservas vencidas hace más de una hora cuya orden no tiene
  intentos de pago abiertos ni vouchers pendientes o aprobados (`subscription.coupon.release-expired`), para devolver el
  cupo del cupón.

## Configuración (todo apagado por defecto)

| Sección | Qué controla |
|---|---|
| `Payments:Transfer:Enabled`, `MaxBytesVoucher`, `MaxVoucherRequestBytes`, `FileScan` | Recepción de constancias (PNG/JPEG, análisis ClamAV) |
| `Payments:Culqi:Enabled`, `EnableTestCharges`, `EnableTestCards`, `EnableTestRecurringCharges` | Checkout, cargos, tarjetas y cargos recurrentes de prueba |
| `Payments:Culqi:ThreeDsAuthentication` | Continuación 3DS; solo con el contrato confirmado por Culqi |
| `Payments:Culqi:Notifications` | Recepción de eventos de Culqi con autenticación básica |
| `Payments:Izipay:Enabled`, `EnabledNotifications` | Sesión del formulario e IPN firmada |
| `Payments:Reconciliation:ClosingGraceHours` | 0 = cierre administrativo de intentos deshabilitado |
| `Payments:Cards` (versión, texto y URL de las condiciones de tarjeta y de renovación) | Sin ellos no se registran tarjetas ni se aceptan renovaciones |
| `Payments:AutomaticRenewal` | Renovación automática con tarjeta guardada (apagada por defecto) |

## Probar Culqi e Izipay en sandbox

Solo con las cuentas y credenciales de **pruebas** de cada proveedor y sus **tarjetas de prueba** (aprobada, rechazada,
con 3DS…), que publican Culqi e Izipay en su documentación. En sandbox no se mueve dinero real, así que no hace falta
devolver nada; la devolución (extorno) se implementará cuando se defina su política.

**1. Credenciales en user-secrets** (nunca en `appsettings.json`, en el chat ni en el repositorio). Se configuran una vez
y sirven para la API y el Worker:

```bash
# Culqi (panel de integración, modo pruebas: claves que empiezan con pk_test_ y sk_test_)
dotnet user-secrets set "Payments:Culqi:PublicKey" "<clave pública de pruebas>" --project InvoiceSystemPE.WebAPI
dotnet user-secrets set "Payments:Culqi:PrivateKey" "<clave privada de pruebas>" --project InvoiceSystemPE.WebAPI
dotnet user-secrets set "Payments:Culqi:Notifications:User" "<usuario que configures en el webhook de Culqi>" --project InvoiceSystemPE.WebAPI
dotnet user-secrets set "Payments:Culqi:Notifications:Password" "<contraseña que configures en el webhook de Culqi>" --project InvoiceSystemPE.WebAPI

# Izipay (back office de pruebas)
dotnet user-secrets set "Payments:Izipay:MerchantCode" "<código de comercio de pruebas>" --project InvoiceSystemPE.WebAPI
dotnet user-secrets set "Payments:Izipay:ApiKey" "<clave API de pruebas>" --project InvoiceSystemPE.WebAPI
dotnet user-secrets set "Payments:Izipay:HashKey" "<clave hash de pruebas>" --project InvoiceSystemPE.WebAPI
dotnet user-secrets set "Payments:Izipay:RsaPublicKey" "<clave pública RSA del formulario>" --project InvoiceSystemPE.WebAPI
```

**2. Encender solo lo que se va a probar**, también en user-secrets (`true`): `Payments:Culqi:Enabled`,
`Payments:Culqi:EnableTestCharges`, `Payments:Culqi:EnableTestCards`, `Payments:Culqi:Notifications:Enabled`,
`Payments:Izipay:Enabled` y `Payments:Izipay:EnabledNotifications`. La URL de Culqi ya viene en `appsettings.json`
(`Payments:Culqi:UrlBase`); la de Izipay se configura con `Payments:Izipay:SessionUrl` (operación de token del ambiente
de pruebas, según el manual de Izipay).

**3. Túnel para las notificaciones.** Culqi e Izipay envían sus avisos a una URL pública HTTPS; en local se usa un
túnel hacia la API:

```bash
cloudflared tunnel --url https://localhost:7176      # o: ngrok http https://localhost:7176
```

Con la URL que muestra el túnel (`https://<algo>.trycloudflare.com`):
- en el panel de Culqi (pruebas), webhook: `https://<túnel>/api/notifications/culqi`, con el usuario y la contraseña
  del paso 1;
- en Izipay: `dotnet user-secrets set "Payments:Izipay:NotificationUrl" "https://<túnel>/api/notifications/izipay"`
  (y la misma URL en el back office si el contrato lo pide).

La URL del túnel cambia cada vez que se abre; actualizarla en ambos lados. No dejar el túnel abierto sin uso.

**4. Recorrido sugerido:** orden de un plan → checkout (`POST /api/settings/plan/orders/{id}/checkout`) → pago con
tarjeta de prueba aprobada → aviso del proveedor por el túnel → `verify-payment` → período aplicado. Repetir con una
tarjeta rechazada (no se aplica nada) y con una tarjeta guardada (`/api/settings/plan/cards`).

## Reglas de seguridad

- Las credenciales SOL y el certificado de cada empresa son independientes de las credenciales de integración. Se conserva el mantenimiento por empresa, con permisos, reautenticación, auditoría, alertas de vencimiento y aislamiento multiempresa.
- SQL conserva referencias, versión, huella, vencimiento y estado de las credenciales; las claves SOL y el material privado recuperable se protegen en un almacén de secretos con acceso mínimo, rotación y respaldo de llaves. Si se requiere almacenar datos cifrados en una tabla, usar cifrado autenticado y llaves externas; Base64 es solo codificación, no protección.
- El ingreso de credenciales valida el tamaño del usuario SOL y del titular antes de escribir secretos; una prueba confirma que una entrada inválida no escribe en el almacén. Los endpoints del portal exigen empresa activa; el guardado comprueba la empresa antes de escribir secretos y antes de publicar sus referencias bajo bloqueo de cuenta. Una prueba SQL verificó la desactivación durante la escritura. Los secretos escritos antes de una interrupción pueden quedar huérfanos; su limpieza y los envíos del Worker de empresas desactivadas requieren política y validación antes de producción.
- Resolver el ciclo de vida completo del certificado: validación, titular/RUC cuando corresponda, vigencia, importación, lectura, reemplazo, invalidación de caché, restauración y auditoría sin registrar secretos. El código actual admite PFX de hasta 100 KB y lo envía como secreto Base64; Key Vault Secrets tiene límite de 25 KB por secreto. Evaluar Key Vault Certificates o almacenamiento cifrado con llave externa según compatibilidad de firma y tamaños, sin asumir que un cambio es automático. Fuentes: https://learn.microsoft.com/en-us/azure/key-vault/secrets/about-secrets y https://learn.microsoft.com/en-us/azure/key-vault/certificates/tutorial-import-certificate.
- El navegador nunca recibe una API key privada de integrador. La key generada por integración se muestra una vez y se guarda como hash; se puede revocar, vencer y rotar. Un secreto que el sistema deba recuperar requiere cifrado y control de llaves, no un hash.
- Para clientes de servidor se evalúa conservar la API key actual o intercambiarla por un token de acceso breve; este intercambio no elimina el riesgo de robo de la key y requiere definir revocación y scopes. Para una SPA de terceros se contempla OAuth Authorization Code + PKCE, consentimiento, empresa y scopes, con orígenes y redirecciones exactas. OAuth todavía no está implementado. Fuente: https://datatracker.ietf.org/doc/html/rfc9700.
- CORS limita navegadores, no autentica servidores; la autorización siempre verifica integración/usuario, cuenta, empresa, plan y permisos. No abrir CORS global ni confiar en un RUC enviado por el cliente para seleccionar empresa.
- No almacenar número completo de tarjeta ni CVV en InvoiceSystem. El CVV no se puede conservar después de autorizar, ni cifrado. La opción «guardar tarjeta» utilizará exclusivamente la tokenización de la pasarela; SQL guardará la referencia del proveedor, marca, últimos cuatro dígitos, vencimiento cuando el proveedor lo permita, consentimiento y estado. Fuente: https://www.pcisecuritystandards.org/faqs/are-merchants-allowed-to-request-card-verification-codes-values-from-cardholders/.

## Contratos del titular

- Plan y consumo: `GET /api/settings/plan` y `GET /api/settings/plan/catalog` (textos en el idioma de la solicitud).
  `documentTestLimit` y `usedTestDocuments` abarcan todo el período de prueba.
- Cotizaciones: `POST /api/settings/plan/quote`, `coupon-quote` y `change-quote`. Presentar ciclo, precio, descuento,
  crédito, costo e inicio propuesto según lo que devuelva el backend; una cotización no cobra ni activa.
- Órdenes: `GET` y `POST /api/settings/plan/orders`; `POST orders/coupon`, `orders/change` y sus rutas `accept`,
  `release` y `apply-without-charge`. Conservar la clave de idempotencia durante reintentos del mismo contenido.
- El listado de órdenes incluye estado del intento, pago verificado, período aplicado, cupón, voucher opcional e
  incidencia de pago opcional. Un pago verificado es una confirmación histórica de la pasarela y no significa ausencia
  de disputa, reversión o devolución posterior. Una transferencia se presenta mediante voucher.
- Medios de pago disponibles: `GET /api/settings/plan/payment-methods`; datos para transferir: `GET .../transfer`.
- Voucher: `POST` y `GET /api/settings/plan/orders/{id}/voucher`. La carga requiere aceptar condiciones y está sujeta a
  tamaño y análisis. Para otra evidencia tras un rechazo, se pide una orden nueva; no se reemplaza el archivo.
- API keys: `GET`/`POST /api/settings/api-keys` y `POST /api/settings/api-keys/{id}/revoke`. Respetar plan, permisos,
  ambiente, reautenticación y la entrega única del secreto.
- Plan a medida: `/api/settings/plan/custom` y sus rutas `{requestId}/proposal(s)`, `{requestId}/withdraw`,
  `proposals/{proposalId}/accept`, `proposals/{proposalId}/orders`, `{requestId}/immediate-quote`,
  `proposals/immediate-orders` y `orders/{orderId}/apply-free`. Aceptar una propuesta no equivale a pagar ni activar.
- Tarjetas: `/api/settings/plan/cards` (`GET` lista, `POST` registra), `terms`, `{cardId}/acceptance`,
  `{cardId}/disable` y `{cardId}/delete-provider`.
- Renovación automática: `/api/settings/plan/renewal` (`GET` estado, `POST` autoriza), `terms`, `projection` y
  `revoke`. La autorización es opcional; al revocarla, informar si el servidor devuelve un cargo pendiente.

## Checkout y seguimiento del titular

- `POST /api/settings/plan/orders/{id}/checkout` prepara el intento y `GET` de la misma ruta recupera su estado.
  `POST .../{id}/verify-payment` consulta al proveedor; el navegador no confirma el pago.
- Izipay: `POST .../{id}/izipay/session` prepara el formulario y `GET .../{id}/izipay` consulta su estado.
- `POST` y `GET .../{id}/tokenized-charge` inician y consultan un cargo con token temporal; `.../tokenized-charge/authentication`
  continúa una vez un cargo que pidió 3DS. La creación exige reautenticación. No reenviar un cargo con resultado
  desconocido; `POST .../{id}/reconcile-payment` (con reautenticación) consulta la referencia antes de aplicar.
- La API puede devolver pago verificado pendiente de aplicación o incidencias posteriores: mostrar ambos estados. Si la
  pasarela está deshabilitada, informarlo y mantener la transferencia solo cuando el servidor la admita.

## Panel de plataforma

- Es independiente de los roles de empresa. Respetar permisos de plataforma, MFA y reautenticación de cada controlador;
  ocultar una acción en la interfaz no reemplaza la autorización del servidor.
- `GET /api/platform/panel/trends?months=12` (3 a 24): por mes de Perú, cuentas nuevas, primeras contrataciones,
  vencidas sin renovar, períodos aplicados con su importe y lo cobrado por pasarela menos devoluciones (auditado).
- `GET /api/platform/panel` y `/accounts`; por cuenta, `/accounts/{accountId}/periods` y `/payments`. Los importes de
  períodos aplicados no equivalen a ingresos conciliados.
- Seguimiento: `GET /api/platform/panel/pending-attempts`, `pending-cards` y `payment-incidents`; acciones
  `orders/{orderId}/reconcile`, `orders/{orderId}/close-attempt`, `cards/{cardId}/query-deletion`,
  `cards/{cardId}/reconcile-record`, `payment-incidents/{paymentId}/review` y `accounts/{accountId}/reinstate`. Exigen
  permisos de resolución y reautenticación; nunca reenvían cobros automáticamente.
- `/api/platform/vouchers` lista pendientes; `/resolved`, `/{id}/file` y `/{id}/resolve` (decisión, motivo y datos
  bancarios verificados al aprobar). Revisa un operador distinto de quien envió el voucher.
- `/api/platform/plans` (con `{code}`, `{code}/benefits` y `{code}/translations/{language}`), `/api/platform/coupons`,
  `/api/platform/custom-plans/requests`, `/api/platform/financial-institutions` y
  `/api/platform/transfer-destinations` administran catálogo, promociones y cuentas de destino. Permisos de plataforma:
  `GET /api/platform/permissions/assignments`, `POST users/search` (correo en el cuerpo, auditado) y
  `POST users/{id}` para asignar o retirar con motivo; nadie cambia sus propios permisos.

## Integración en el frontend

- Reutilizar la sesión, guardas, interceptores, ConfirmService, AlertService, ToastService, componentes y tokens del frontend. Comprobar el envoltorio ApiResponse y el manejo real de errores de middleware; las descargas son archivos, no respuestas JSON envueltas.
- Confirmar operaciones irreversibles, mostrar cargas y errores claros, conservar el estado tras recargar y no confiar en datos calculados por el cliente para cobrar. Manejar 401, 403, 409 y 429; no repetir una solicitud de pago incierta.
- Documentar contratos efectivamente integrados y limitaciones. Al verificar, cubrir los flujos relevantes, modo claro y oscuro, responsive y compilación; las pruebas finales integrales continúan diferidas por decisión del usuario.