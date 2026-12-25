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
- Órdenes idempotentes (`claveIdempotencia`); el importe que vio el titular viaja en la orden y se revalida (precio,
  plan, cupón, titular) bajo el bloqueo antes de cobrar.
- Devolución total, disputa o reversión bloquean el período afectado (y los que dependan de su crédito) para revisión;
  no se levanta solo. Un operador con `plataforma.pagos.resolver` y reautenticación lo levanta con
  `POST /api/plataforma/panel/cuentas/{cuentaId}/rehabilitar` (motivo obligatorio, auditado), solo cuando todas las
  incidencias de la cuenta ya se revisaron; se rehabilitan los períodos que aún no terminan.
- Renovación manual: la orden de cambio "al finalizar" con el mismo plan es la renovación (el nuevo período empieza
  cuando termina el actual). El Worker avisa por correo a los propietarios 7, 3 y 1 día antes y el mismo día
  (`alerta.renovacion-Nd` en la auditoría, una vez por día), salvo que ya exista un período siguiente; el panel y la
  pantalla del plan muestran el mismo aviso. No cobra ni renueva nada por sí solo.
- Reservas de cupón: el Worker libera cada hora las reservas vencidas hace más de una hora cuya orden no tiene
  intentos de pago abiertos ni vouchers pendientes o aprobados (`suscripcion.cupon.liberar-vencida`), para devolver el
  cupo del cupón.

## Configuración (todo apagado por defecto)

| Sección | Qué controla |
|---|---|
| `Pagos:Transferencia:Habilitado`, `MaxBytesVoucher`, `MaxBytesSolicitudVoucher` | Recepción de constancias (PNG/JPEG, análisis ClamAV) |
| `Pagos:Culqi:Habilitado`, `HabilitarCargosPrueba`, `Autenticacion3DS` | Checkout y cargos de prueba; 3DS solo con contrato confirmado |
| `Pagos:Izipay:Habilitado`, `NotificacionesHabilitadas` | Sesión del formulario e IPN firmada |
| `Pagos:Conciliacion:HorasGraciaCierre` | 0 = cierre administrativo de intentos deshabilitado |
| `TarjetasPago` (versión y URL de condiciones) | Sin ambos, no se registran tarjetas ni se aceptan renovaciones |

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

- Plan y consumo: GET /api/configuracion/plan y GET /api/configuracion/plan/catalogo. Los campos LimitePruebaComprobantes y ComprobantesPruebaUsados abarcan todo el período de prueba.
- Cotizaciones: POST /api/configuracion/plan/cotizacion, cotizacion-cupon y cotizacion-cambio. Presentar ciclo, precio, descuento, crédito, costo e inicio propuesto según lo que devuelva el backend; una cotización no cobra ni activa.
- Órdenes: GET y POST /api/configuracion/plan/ordenes; POST ordenes/cupon, ordenes/cambio y rutas de aceptación, liberación o aplicación sin cobro que figuran en SuscripcionController. Conservar la clave de idempotencia durante reintentos del mismo contenido.
- El listado de órdenes incluye estado del intento, pago verificado, período aplicado, cupón, voucher opcional e incidenciaPago opcional. PagoVerificado es confirmación histórica de pasarela y no significa ausencia de disputa, reversión o devolución posterior. Una transferencia se presenta mediante voucher.
- Voucher: POST y GET /api/configuracion/plan/ordenes/{id}/voucher. La carga requiere aceptar condiciones y está sujeta a tamaño y análisis. Mostrar pendiente, aprobado o rechazado y su motivo. Para otra evidencia tras rechazo, solicitar una nueva orden; no reemplazar silenciosamente el archivo.
- API keys: GET/POST /api/configuracion/api-keys y POST /api/configuracion/api-keys/{id}/revocar. Respetar plan, permisos, ambiente, reautenticación y la entrega única del secreto.
- Plan personalizado: /api/configuracion/plan/personalizado y sus rutas para solicitudes, propuestas, aceptación, cotización y órdenes. Aceptar una propuesta no equivale a pagar ni activar el plan. Con un plan pagado vigente, la propuesta aceptada se aplica al terminar el período (`propuestas/{id}/ordenes`) o de inmediato (`{solicitudId}/cotizacion-inmediata` y `propuestas/ordenes-inmediatas`, que cobran la diferencia); una orden de importe cero desde el acceso inicial se aplica con `ordenes/{id}/aplicar-gratis`. Las órdenes indican `dePropuesta`.
- Tarjetas: /api/configuracion/plan/tarjetas, condiciones, aceptación y retiro; renovación: /api/configuracion/plan/renovacion, condiciones, proyección, autorización y revocación. La autorización es opcional. Al revocarla, informar si el servidor devuelve cargoPendiente: un cargo ya iniciado puede requerir conciliación.

## Checkout y seguimiento del titular

- Para una orden, `POST /api/configuracion/plan/ordenes/{id}/checkout` prepara el intento y `GET` de la misma ruta recupera su estado. `POST .../{id}/verificar-pago` consulta al proveedor; el navegador no confirma el pago.
- `POST` y `GET .../{id}/cargo-tokenizado` inician y consultan un cargo de prueba con token temporal del proveedor. La creación exige reautenticación. No reenviar un cargo con resultado desconocido. `POST .../{id}/conciliar-pago` también exige reautenticación y consulta la referencia antes de aplicar.
- La API puede devolver pago verificado pendiente de aplicación o incidencias posteriores. Mostrar ambos estados y no sustituirlos por un mensaje de plan activado. Si la pasarela está deshabilitada, informar su indisponibilidad y mantener la opción de transferencia solo cuando el servidor la admita.

## Panel de plataforma

- Es independiente de los roles de empresa. Antes de mostrar o ejecutar operaciones, respetar permisos de plataforma, MFA y reautenticación requeridos por cada controlador; ocultar una acción en UI no reemplaza la autorización del servidor.
- GET /api/plataforma/panel/tendencias?meses=12 (3 a 24): por mes de Perú, cuentas nuevas, primeras contrataciones, vencidas sin renovar, períodos aplicados con su importe y lo cobrado por pasarela menos devoluciones (auditado).
- GET /api/plataforma/panel y /cuentas; por cuenta, /cuentas/{cuentaId}/periodos y /pagos. Los importes de períodos aplicados no equivalen a ingresos conciliados; el historial de pagos omite referencias de proveedor y muestra devoluciones e incidencias.
- Seguimiento: `GET /api/plataforma/panel/intentos-pendientes`, `tarjetas-pendientes` e `incidencias-pago`. Las acciones de conciliación y revisión exigen permisos de resolución y reautenticación; verificar las firmas en `PlataformaPanelController` y no reenviar cobros automáticamente.
- /api/plataforma/vouchers lista pendientes; /resueltos admite cuentaId y aprobado; /{id}/archivo descarga evidencia y /{id}/resolver requiere decisión, motivo y datos bancarios verificados cuando se aprueba. La revisión debe ser de otro operador distinto de quien envió el voucher.
- /api/plataforma/planes y /api/plataforma/cupones administran el catálogo y promociones; /api/plataforma/planes-personalizados/solicitudes gestiona propuestas y cierres. Permisos de plataforma: `GET /api/plataforma/permisos/asignaciones`, `POST /usuarios/buscar` (correo en el cuerpo, auditado) y `POST /usuarios/{id}` para asignar o retirar con motivo; nadie cambia sus propios permisos y solo reciben permisos personas con MFA.

## Integración en el frontend

- Reutilizar la sesión, guardas, interceptores, ConfirmService, AlertService, ToastService, componentes y tokens del frontend. Comprobar el envoltorio ApiResponse y el manejo real de errores de middleware; las descargas son archivos, no respuestas JSON envueltas.
- Confirmar operaciones irreversibles, mostrar cargas y errores claros, conservar el estado tras recargar y no confiar en datos calculados por el cliente para cobrar. Manejar 401, 403, 409 y 429; no repetir una solicitud de pago incierta.
- Documentar contratos efectivamente integrados y limitaciones. Al verificar, cubrir los flujos relevantes, modo claro y oscuro, responsive y compilación; las pruebas finales integrales continúan diferidas por decisión del usuario.