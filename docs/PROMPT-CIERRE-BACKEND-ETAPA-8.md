# Prompt: pendientes y cierre del backend — etapa 8

Trabaja únicamente en el backend de InvoiceSystemPE (facturación electrónica SUNAT, Perú): `D:\GIT\ZIARON Technologies\InvoiceSystemPE-API`, rama actual `feature/etapa-8`. El frontend se implementará después. El objetivo es completar los pendientes de backend que puedan resolverse y dejar identificados, con evidencia, los que necesiten decisiones, credenciales, proveedor o pruebas posteriores. No declares listo para producción un flujo parcial o simulado.

## Antes de modificar
1. Revisa el estado de Git y lee `CLAUDE.md`, la sección vigente de `docs/PENDIENTES.md`, `docs/RELEVO-CULQI-3DS-FRONTEND.md`, `docs/RELEVO-SEGURIDAD-COBROS-ETAPA-8.md`, `docs/AUDITORIA-TRAZABILIDAD.md` y `docs/PLAN-SEGURIDAD-COBROS.md`. Los documentos antiguos pueden contradecirse: contrasta cada afirmación con el código actual.
2. Reutiliza lo implementado: servicios de planes, órdenes, cotizaciones, cupones, cambios, vouchers y plataforma; endpoints de Izipay; auditoría y eventos técnicos; y telemetría OpenTelemetry. No rehagas la opción administrativa de cerrar intentos ni el saneamiento de telemetría.
3. Verifica que sigues en `feature/etapa-8`. Hay cambios staged y en working tree: preserva ambos y no hagas `git add`, commit, push ni PR sin autorización. Si modificas un archivo staged, conserva su versión staged y deja tu edición adicional sin stage.

## Pendientes y prioridades

### 1. Culqi 3DS y conciliación
- Revisa `ClienteCulqi`, `CargosTokenizadosService`, sus interfaces, endpoints y pruebas. El adaptador ya verifica que la respuesta del cargo corresponda a la orden y al importe y acepta un identificador de dispositivo. Un resultado incierto no se reenvía automáticamente.
- Falta implementar la continuación posterior al desafío 3DS. La documentación oficial describe enviar `authentication_3DS` con el mismo token y dispositivo, pero las páginas https://docs.culqi.com/es/documentacion/culqi-3ds/v1/uso-libreria/ y https://docs.culqi.com/es/documentacion/culqi-3ds/flujo-con-3ds/ discrepan sobre los códigos HTTP. Confirma el contrato vigente con fuentes oficiales y no consideres un código HTTP aislado como prueba de pago.
- Implementa contratos, validaciones y pruebas locales que sean seguros con la información verificable. Para la segunda solicitud, define cómo correlacionar el desafío con el intento y cómo evitar dos cobros ante una respuesta perdida; no hagas el segundo cargo si no puede garantizarse una condición segura. Mantén el flujo deshabilitado si no se puede comprobar el contrato.
- Documenta qué debe confirmar Culqi: códigos y cuerpos de cargo creado, desafío, aprobación y rechazo; reutilización y vigencia del token; idempotencia y consulta independiente; credenciales sandbox y tarjetas de prueba. Nunca pidas ni incluyas credenciales reales en el chat o repositorio. No almacenes PAN, CVV, tokens temporales ni secretos en logs o base de datos.
- El cierre administrativo de intentos inciertos ya existe y exige una gracia configurada, autorización, MFA, reautenticación y auditoría; un pago tardío queda en revisión. Revísalo sin rehacerlo. Sigue pendiente que el usuario decida el plazo de gracia y la política para pagos tardíos. No liberes ni reenvíes automáticamente un intento cuyo resultado sea incierto.

### 2. Izipay y pasarelas
- Izipay ya tiene preparación interna, endpoints de sesión y estado y un receptor IPN firmado. Revisa correlación, concurrencia, idempotencia, autenticidad, errores y recuperación; implementa solo mejoras verificables. No tomes el código `00` ni una respuesta del navegador como prueba suficiente sin validar el contrato y el estado del proveedor.
- La validación en sandbox, firma real, reintentos, `urlIPN`, `dateTimeTransaction`, consulta independiente y pruebas con proveedores quedan para la etapa final o cuando existan recursos. No actives cobros reales. Revisa asimismo los flujos de transferencia/voucher, renovación y tarjeta tokenizada existentes sin inventar protocolos.

### 3. Reglas comerciales pendientes de decisión
- Documenta de forma concreta las opciones y efectos de: plazo de gracia para intentos inciertos; pago tardío tras cierre; saldo a favor y vigencia; reembolsos totales o parciales; disputas y suspensión o restitución del servicio. No elijas por el usuario políticas que afecten dinero.
- Mantén las protecciones provisionales de revisión de incidencias, bloqueo del crédito afectado y no duplicación de pagos. Comprueba que la aplicación de la suscripción y la auditoría sean seguras ante fallos parciales y concurrencia.

### 4. Auditoría, seguridad y observabilidad
- Inventaría los eventos críticos ya registrados y los huecos de alta, edición, anulación, permisos, credenciales, emisión, pagos y acciones administrativas. Mejora lo verificable, con actor, cuenta/empresa, resultado y correlación; conserva las transacciones existentes. No afirmes cobertura total sin evidencia.
- Define la preparación técnica de retención, archivo y protección contra alteraciones, pero no actives borrado automático ni fijes plazos legales sin decisión y asesoría correspondiente. La cola técnica actual es de mejor esfuerzo, no garantiza persistencia; documenta su comportamiento ante fallos y saturación.
- Verifica la sanitización de OpenTelemetry, incluyendo URL completa, ruta, parámetros SQL, cabeceras, excepciones y secretos, con pruebas. La exportación está deshabilitada por defecto. Configurar y probar un recolector real, monitoreo del motor SQL/planes, Datadog o Azure queda para el despliegue.
- Revisa índices conforme a consultas y planes reales disponibles; no añadas índices indiscriminadamente ni crees tablas por mes/año sin medición. El usuario quiere consultas ágiles, teniendo en cuenta también el costo de escritura.

### 5. Modelo, pruebas y documentación
- Conserva una sola migración inicial. Si cambias el modelo, mantén coherentes migración, diseñador y snapshot y verifica `dotnet ef migrations has-pending-model-changes`. El usuario recreará manualmente su base de datos: no la modifiques ni elimines.
- Ejecuta compilación y pruebas técnicas apropiadas para cada cambio, incluidos casos de éxito, rechazo, 3DS, respuesta incierta, concurrencia, repetición, aislamiento y exposición de datos. Las pruebas completas con SUNAT beta, sandbox de proveedores y SQL Server LocalDB explícitas se harán al final, cuando el usuario tenga recursos. Diferir las pruebas externas no significa activar pagos sin validación.
- Actualiza `docs/PENDIENTES.md` y el relevo con el estado real. Entrega al usuario una lista separada: backend terminado y probado; backend parcial; decisiones requeridas; validaciones externas diferidas; endpoints y contratos que deberá consumir el frontend. Incluye archivos creados y modificados y resultados concretos.

## Reglas del usuario
- No implementar frontend en esta tarea. No hacer commit, push, PR ni `git add` sin autorización expresa.
- Archivos backend modificados o nuevos, incluidos `.cs` y `.md`: CRLF uniforme y ningún salto de línea final después del último carácter. Mantener formato legible y convenciones del proyecto.
- No hardcodear secretos, claves, direcciones de proveedores ni valores operativos configurables. Usar configuración y almacenes de secretos apropiados. Base64 no cifra.
- No modificar ni borrar la base de datos del usuario. No realizar pagos ni llamadas reales no autorizadas. Azure, despliegue, correo/SMS real y pruebas integrales externas quedan para la etapa final.
- Demo solo para usuario registrado y sin API pública. Mantener aislamiento multiempresa, permisos y MFA existentes.