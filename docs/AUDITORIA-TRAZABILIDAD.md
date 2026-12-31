# Auditoría y trazabilidad

Estado al 04/12/2026 (backend implementado en local; frontend pendiente). Pendientes en `PENDIENTES.md`.

## Dos registros separados

| | Auditoría de negocio (`Audit`) | Eventos técnicos (`TechnicalEvent`) |
|---|---|---|
| Pregunta | Quién hizo qué, en qué empresa y con qué resultado | Qué falló, qué tardó y dónde |
| Escritura | Síncrona, en el mismo `DbContext` (y en la transacción de negocio cuando existe) | Cola en memoria acotada + `TechnicalEventRecorder` en lotes (mejor esfuerzo) |
| Si la base de datos no responde | La operación de negocio también falla (no hay operación sin auditoría) | El lote se descarta, queda un aviso en el log y suma a `invoicesystem.events-tecnicos.descartados` |
| Si hay un pico | No aplica | Con la cola llena, `Register` devuelve `false` sin bloquear y se cuenta el descarte |
| Datos | Acción, resultado (`exito`/`denegado`/`failed`), cuenta, empresa, usuario, entidad, detalle JSON sin secretos, IP y seguimiento | Origen (`api`/`worker`/`browser`), tipo, plantilla de ruta, método, estado, duración, tipo de error o mensaje depurado, seguimiento, usuario y empresa del token |

El código de seguimiento (`Correlation`) es `HttpContext.TraceIdentifier` en la API (el mismo que ve el usuario en un error 500, `metadata.traceId`) y el `TraceId` de la actividad en el Worker. `CompleteAuditInterceptor` completa IP, seguimiento y resultado aunque un repositorio cree el registro sin ellos.

## Cobertura

Ya existían: seguridad de la cuenta, perfiles y accesos, API keys, planes, órdenes, pagos, cupones, vouchers, catálogos de plataforma y desactivación de empresa.

Agregado:

- Emisión de comprobantes (`document.issued`, dentro de la transacción antes de confirmar) y de guías (`despatchAdvice-remision.emitida`, igual).
- Solicitud de anulación (`document.voiding-solicitada`, resumen o baja con su motivo).
- Series (`series.created`, `series.status-changed`).
- Credenciales SUNAT (`company.credentials-sunat.guardadas`: solo el vencimiento del certificado, nunca usuario, clave ni certificado).
- Webhooks (creado, actualizado, secreto regenerado, eliminado; se guarda solo el servidor de la URL).
- Empresa registrada y actualizada.
- Accesos denegados (`access.denegado`, resultado `denegado`): toda respuesta 403 de un usuario con sesión, con método y plantilla de ruta. Se escribe en un alcance propio para no guardar cambios a medio hacer de la solicitud; si falla, queda en el log.
- Consultas de la auditoría y de los eventos técnicos (se auditan con sus filtros).
- Pagos y suscripciones (04/12/2026, noche), en la misma operación que el cambio: `payment.verified` (cualquier pasarela, sin referencias del proveedor), `subscription.period.apply`, `subscription.voucher.registrar`, `subscription.change.accept` y `payment.izipay.session` (sin token). La creación de órdenes no se audita (son cotizaciones sin efecto económico). El cierre de un intento sin cobro se audita como `platform.payments.attempt.close` con su motivo, en la misma transacción.

Eventos técnicos: errores no controlados y tiempos agotados (solo el tipo de excepción), solicitudes sobre `Observability:SlowRequestThresholdMs`, fallos de cada ciclo del Worker (`WorkCycle`: webhooks, gre, alertas, renovaciones, sunat) y errores del navegador. Métricas: `invoicesystem.api.request.duration` (método, plantilla, estado) y `invoicesystem.worker.cycle.duration` (trabajo, fallido).

No cubierto todavía: 401 y 429 (se ven en métricas, no se auditan para no llenar la tabla con ataques), operaciones de solo lectura de negocio y descargas masivas, y la exportación OpenTelemetry está lista pero apagada (sección `OpenTelemetry`; ver `PENDIENTES.md`).

## Endpoints

| Endpoint | Quién | Notas |
|---|---|---|
| `GET api/platform/audit` | Personal con `platform.audit.consultar` y reautenticación con MFA | Filtros: `accountId`, `companyId`, `userId` (públicos), `action` (prefijo), `result`, `from`/`until` (UTC, por defecto 7 días, máximo 93), `correlation`, `pageNumber`, `size` (1–100). Responde `haySiguiente` sin `COUNT`. |
| `GET api/platform/events-tecnicos` | Mismo permiso | Filtros: `source`, `type`, rango, `correlation`, página. No expone el `Id` interno. |
| `GET api/security/audit` | Administrador de la empresa (`security.administrar`) con reautenticación | Siempre la empresa del token; ignora cuenta y empresa enviadas; no muestra IP. |
| `POST api/telemetria/client-errors` | Público, solo desde el frontend (`[TrustedOrigin]`) | Cuota por IP `RateLimit:ClientErrorsPerWindow`, cuerpo de 16 KB como máximo, responde 202. Usuario y empresa salen del token, nunca del cuerpo. Quita caracteres de control, consulta y fragmento de la ruta, y oculta tokens JWT/Bearer, correos, números largos y cadenas largas tipo clave. |

Todos responden con `Cache-Control: no-store` (excepto la recepción de errores). No hay endpoints para editar ni borrar registros.

## Índices

Se reutilizan los existentes: `Audit(UserId, Date, Id)`, `(CompanyId, Action, Date)`, `(AccountId, Date)` y `(CompanyId, Date)`. Una consulta de plataforma sin cuenta/empresa/usuario se ordena por la clave primaria (creciente al insertar) para recorrer la tabla hacia atrás y detenerse al llenar la página; se acota con el rango obligatorio de 93 días. No se agregó índice por `Date` sin medición. `TechnicalEvent` solo tiene `(Type, Id)`; la clave `Id` creciente sirve para ordenar por fecha. Medir con planes reales antes de agregar más.

## Propuesta pendiente de aprobación

- Retención: auditoría de negocio y de seguridad al menos 5 años (plazo habitual para sustentar comprobantes y operaciones; confirmar con contador/legal); eventos técnicos 90 días. No hay borrado automático: cuando se apruebe, un trabajo que archive (exportar a almacenamiento inmutable) y luego elimine por lotes por fecha.
- Protección contra alteración: en producción, el usuario de la aplicación sin permisos `UPDATE`/`DELETE` sobre `Audit` (`DENY`), o tabla ledger de solo inserción de SQL Server/Azure SQL; copias exportadas a almacenamiento con retención inmutable. Requiere decidir el motor y el despliegue. La aplicación solo inserta en `Audit` (ningún código la actualiza ni borra), así que el `DENY` no rompe nada. Script a ejecutar por el administrador al desplegar, con el usuario real de la aplicación (no se ejecutó):

```sql
DENY UPDATE, DELETE ON dbo.Auditoria TO [usuario_aplicacion];
DENY UPDATE, DELETE ON dbo.TechnicalEvent TO [usuario_aplicacion]; -- solo si los eventos técnicos también deben ser inalterables
```

  El archivado y depuración, cuando se apruebe la política, debe correrlo otra identidad con permiso explícito y dejar constancia.
- Particiones: no se justifican sin volumen medido. Reevaluar si `Audit` supera decenas de millones de filas o si el archivado por fecha se vuelve costoso.
- Exportador: implementado y apagado (`OpenTelemetry:Enabled`); elegir y probar el recolector (Datadog/Azure Monitor/Collector) en el despliegue. Configuración posterior: `OpenTelemetry:Endpoint` (por ejemplo `http://localhost:4317` del agente o del Collector), `Protocol`, `SamplingFraction` y `Environment`; Datadog acepta OTLP en su agente; Azure Monitor, mediante el Collector o su exportador. Lo que se exporta pasa por `SensitiveDataProcessor` (ver `PENDIENTES.md`).
- Monitoreo de SQL Server y planes de ejecución: no implementado. En el despliegue, activar Query Store en la base (`ALTER DATABASE … SET QUERY_STORE = ON`) o Datadog Database Monitoring con un usuario de solo lectura de vistas de rendimiento; `IncludeSqlText` debe seguir en `false` salvo diagnóstico puntual. Ninguna tabla de la aplicación guarda planes de ejecución.

## Frontend

- Hecho: `ManejadorErroresGlobal` + `ReporteErroresService` (sin interceptores ni reintentos, 10 por pestaña, sin repetir mensajes; los errores HTTP no se reportan porque la API ya los registra) y `/security/activity` (filtros por tipo, resultado y fechas en hora de Perú, paginación por `haySiguiente`).
- Pendiente: visor de plataforma (auditoría y eventos técnicos). El UI todavía no tiene sección de plataforma ni manejo de permisos de plataforma; hay que diseñarla junto con las demás pantallas administrativas.