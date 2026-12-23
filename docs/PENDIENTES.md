# Pendientes y dudas por confirmar

Única lista de lo que falta y de lo que hay que **confirmar antes de darlo por cierto**. Al resolver algo: quitarlo de
aquí y pasar la conclusión, con su fuente, al documento que corresponda (`EMISION-SUNAT.md`, `COBROS.md`,
`SEGURIDAD.md`…). Última depuración: 05/12/2026.

**Orden de trabajo (decisión de Wilmer):** primero todo lo funcional, con implementaciones locales o deshabilitadas;
proveedores, infraestructura, pruebas integrales y pase a producción, en la etapa final. Conectar un proveedor debe ser
solo agregar su adaptador y su configuración.

## Migración del contrato de respuestas

Implementado en código: `ApiResponse<T>` reside en Application y reemplaza `OperationResult<T>` y `AuthenticationResult<T>`. Los controladores usan respuestas preparadas en Application y códigos HTTP explícitos; se eliminaron los helpers y atributos de mensaje, y las propiedades compartidas usan nombres en inglés. La revisión semántica de resultados de servicios identificó respuestas sin mensaje solamente en descargas, operaciones 204, procesos internos y protocolos de pasarela. El frontend conserva el contrato completo de errores y sus campos de compatibilidad. Las respuestas de sesión y MFA se preparan en Application; el token de refresco se entrega exclusivamente en la cookie y se comprobó que no aparezca en JSON ni Swagger. Pendientes para el cierre global: pruebas integrales reales, SQL Server y proveedores externos; conservar las excepciones para archivos, 204/205 y notificaciones de pasarelas.

## Centralización de mensajes y validaciones posteriores

Los textos propios están en `AppResponseMessages` y sus códigos en `AppResponseCodes.Messages`. Las respuestas JSON usan `ApiResponse`, con `errorCode`, `messageCode` y `messageCodes` cuando corresponden; los errores HTTP sin cuerpo, incluidos 404 y 405, también reciben mensajes catalogados; los consumidores deben adaptarse a la envoltura. Las descargas, respuestas 204/205 y notificaciones de pasarelas conservan sus contratos; pruebas HTTP verifican las respuestas vacías de Culqi (200 y 401) e Izipay (400). Las acciones con mensajes específicos declaran respuestas de éxito en Swagger; las descargas revisadas documentan sus errores. El frontend conserva los metadatos de reautenticación, muestra identificadores válidos de seguimiento para errores 500, normaliza rutas anidadas de validación y recupera los mensajes JSON de errores al descargar archivos. El interceptor solo procesa solicitudes dirigidas a la API configurada. Se centralizaron los mensajes de las plantillas de correo conservando sus diseños. Se verificaron los códigos de validación, incluidas las rutas anidadas JSON y de las reglas de comprobantes con índices desde cero, y un rechazo de comprobante SUNAT. Una prueba del servicio de guías también verifica la conservación del código y mensaje mediante una respuesta simulada; la validación con SUNAT real y la revisión funcional de las pantallas aún no cubiertas quedan para las pruebas integrales finales.

## 1. Decisiones requeridas (afectan dinero o cumplimiento)

1. **Intentos inciertos o vencidos** (`Pagos:Conciliacion:HorasGraciaCierre`, hoy 0 = deshabilitado): mientras sea 0,
   un intento con resultado desconocido bloquea nuevos pagos de la cuenta hasta conciliarlo. Definir el plazo (por
   ejemplo 24 o 72 horas) y quién puede cerrar intentos (hoy `plataforma.pagos.resolver` con MFA).
2. **Cobro tardío sobre un intento cerrado** (hoy queda en revisión sin activar nada): devolverlo siempre, aplicarlo
   manualmente o dejarlo como saldo a favor; quién lo ejecuta y cómo se registra.
3. **Saldo a favor y crédito:** cómo se usa en la siguiente compra, si vence y si se muestra al titular. Hoy el crédito
   de un período con devolución parcial no se usa (protección provisional).
4. **Reembolsos:** parciales o totales, plazos, quién los aprueba y si suspenden el período.
5. **Disputas (contracargos):** suspender de inmediato o tras un plazo, y cómo se levanta. Hoy devolución total,
   disputa o reversión bloquean el período para revisión y no hay rehabilitación controlada.
6. **Política comercial:** precio y beneficios definitivos, si incluyen IGV, comprobante de la suscripción, prorrateo,
   descuentos en renovaciones, cambio de plan con límites excedidos, combinabilidad de promociones, referidos.
7. **Cupo mensual:** cada guía de remisión consume cupo igual que un comprobante; el mes se cuenta por fecha de registro
   en hora de Perú (una fecha fiscal retroactiva no mueve el consumo). Confirmar ambas reglas.
8. **Retención de auditoría y eventos técnicos** (propuesta: 5 años negocio/seguridad, 90 días técnicos; confirmar con
   contador o asesor legal), archivado inmutable y usuario de base de datos con `DENY UPDATE/DELETE`.
9. **Monitoreo:** proveedor (Datadog, Azure Monitor u otro), muestreo, retención y presupuesto; Query Store o Datadog DBM
   para planes de ejecución.
10. **Registro con correo existente** (M5): hoy responde 409 "Ese correo ya tiene una cuenta" (permite saber si un correo
    existe). Alternativa: responder siempre igual y avisar por correo al dueño.
11. **Sesión única:** si algún cliente necesita sesiones simultáneas (PC y celular), decidir si se permite por plan o
    por usuario.
12. **OAuth/PKCE y scopes** para integradores, y si el intercambio API key → token breve aporta algo.

## 2. Dudas con la norma o SUNAT

| # | Duda | Dónde confirmar |
|---|---|---|
| B1 | Tasa del IGV de 10.5%: a qué emisores aplica, vigencia y cómo saber si la empresa está en el padrón | Ley vigente y página de SUNAT |
| B2 | Monto vigente desde el que la boleta debe identificar al cliente (hoy S/ 700, `ReglasValidacion`) | Reglamento de Comprobantes de Pago |
| B3 | ICBPER por bolsa para 2027 (hoy S/ 0.50, `Emision:IcbperPorBolsa`) | Ley 30884 y su reglamento |
| B4 | Código de producto SUNAT desde el 01/01/2027: confirmar que sigue opcional | Comunicados de SUNAT, enero de 2027 |
| B5 | Catálogo 01, código 25: ¿desde el 01/08/2026 o el 01/01/2027? (no afecta al MVP) | Siguiente versión del Excel de reglas |
| B7 | Si beta acepta el certificado autofirmado (si no, configurar `Sunat:Beta:Certificado`) | Envío a beta |
| B8 | Plazo de envío de la boleta (hoy 3 días, como factura) y de la comunicación de baja en 2027 | Parámetro 004 del Excel y norma |
| B9 | Nueva versión de las reglas de validación antes de enero de 2027 (la nuestra es del 26.08.2026) | cpe.sunat.gob.pe, diciembre y enero |
| B10 | `cbc:Percent` en ítems exonerados e inafectos: hoy `0.00` | Envío a beta |
| B11 | Boleta sin cliente: tipo `0` y número `-` | Envío a beta |
| F2 | Firma RSA-SHA1 y ZIP sin carpeta `dummy`; si beta rechaza, `Sunat:AlgoritmoFirma = SHA256` o agregar la carpeta | Envío a beta |
| F12 | Fecha anterior puede dejar un número mayor con fecha menor; revisar efecto en el resumen diario | Envío a beta |
| G1 | Serie de las notas (`F001` o `FC01`) y si una nota de boleta puede ir por `sendBill` | Hojas de notas y beta |
| G3 | Códigos de `getStatus` (98, 99, 0) en beta | Manual del programador y beta |
| G4 | Contenido exacto del QR y leyendas obligatorias del PDF | Reglamento y guías de SUNAT |
| G6 | ¿Resumen diario para boletas que no pasaron con `sendBill`, o solo para anular? | Decisión de Wilmer |
| G7 | Notas solo sobre factura y boleta internas aceptadas; ampliar a otros documentos solo con modelo, XML y pruebas | Hojas de notas |
| L9 | SIRE: barra final por línea, importes en moneda extranjera, boletas sin cliente (campos 11 a 13 vacíos) | Carga de prueba en SIRE |

## 3. Validación externa (etapa final)

- **SUNAT beta** (en la PC de Wilmer; la nube no llega a SUNAT): primera factura, boleta, nota, baja y resumen
  aceptados (resuelve B7, B10, B11, F2, G1, G3). Procedimiento en `EMISION-SUNAT.md`, sección 2.5. Validar con XSD los
  XML RA y RC (G8).
- **GRE:** no hay beta remota; validar el XML con SFS y credenciales reales antes del envío (`GUIAS-REMISION.md`).
  Detracciones, percepción, retención, anticipos y exportación también en beta/SFS.
- **SQL Server:** numeración (F001-1, F001-2), concurrencia de cupos, pagos, vouchers y cupones. Las 29 pruebas
  LocalDB (`*SqlTests`) se omiten en la nube: correrlas en la PC de Wilmer.
- **Pagos (todo apagado):**
  - Culqi sandbox: autenticación y reintentos de notificaciones, estados, conciliación, tarjetas guardadas, cargos
    recurrentes y devoluciones. 3DS: la documentación oficial se contradice en los códigos 200/201; confirmar por escrito
    el contrato del desafío (código, propiedad y valor), reutilización y vigencia del token, idempotencia del segundo
    cargo y tarjetas de prueba con desafío. Riesgo residual: un cargo creado interpretado como desafío podría duplicar
    el cobro.
  - Izipay sandbox: `ClaveHash` y `ClaveRsaPublica` (user-secrets), `urlIPN` y `dateTimeTransaction` en el formulario,
    respuesta esperada ante 200/400/503, reintentos de la IPN y si existe consulta independiente de la transacción.
  - Transferencias: ClamAV real (solo en red privada), procedimiento de verificación bancaria, limpieza de archivos
    huérfanos.
  - Condiciones de tarjetas y renovación publicadas (versión y URL), con historial inmutable del texto aceptado.
- **Credenciales:** Key Vault real (PFX y SOL), límite de 25 KB por secreto (evaluar Key Vault Certificates), titular/RUC
  y cadena del certificado, limpieza de secretos huérfanos.
- **MFA y celular:** Microsoft/Google Authenticator reales; proveedor de mensajes (Twilio Verify u otro).
- **Consulta de RUC/DNI:** token de Decolecta en user-secrets y confirmar campos de la respuesta y límite gratuito.
- **Frontend:** flujo completo contra la API real (incluida la revisión de constancias por otro operador), capturas en
  claro, oscuro y de 320 px a 4K.

## 4. Infraestructura y despliegue (etapa final)

- Proveedor de correo y dominio emisor (Azure Communication Services recomendado; SPF, DKIM, DMARC, `no-reply@…`).
  Hasta entonces no activar `Correo:RequiereConfirmacion`.
- Azure: presupuesto y alertas, staging y producción, App Service, Azure SQL, Blob (archivos en lugar de carpeta local),
  Key Vault, Application Insights y GitHub Actions.
- Llaves de Data Protection compartidas entre API y Worker (Blob + Key Vault): sin ellas un reinicio invalida MFA y
  referencias de tarjetas.
- `Jwt:Clave` en Key Vault; frontend y API en el mismo dominio (cookie de sesión).
- `ProxyInverso` con las IP reales; límite distribuido de peticiones si hay varias réplicas; tamaños del proxy para la
  carga de constancias.
- Recolector de OpenTelemetry; instrumentar el frontend.
- Copias, restauración comprobada y retención.
- Ubigeos contrastados con la lista oficial de SUNAT/INEI.
- ¿CI con prueba de migraciones sobre un SQL Server temporal? (requiere aceptar la licencia del contenedor).

## 5. Funcional pendiente

- Rehabilitación controlada de un período bloqueado por devolución o disputa.
- Recuperación de reservas de cupón abandonadas.
- Detectar la misma clave de idempotencia con contenido distinto en guías bajo concurrencia SQL.
- Permisos de API key más específicos.
- Panel de plataforma: indicadores con tendencias y conciliación contable.
- Portal de soporte o tickets (definir si es módulo interno).
- Buscar usuario por correo en plataforma (`api/plataforma/permisos/usuarios/{id}` pide el identificador): necesario
  para la pantalla de permisos de plataforma.
- Frontend pendiente: tarjetas guardadas, autorización de renovación (con el aviso `cargoPendiente` al revocar) y
  tarjetas pendientes de conciliar en plataforma; esperan la validación en sandbox.
- Pago con Izipay en el frontend (hecho en código, 05/12/2026): validar en sandbox los campos obligatorios del
  formulario (hoy `postalCode` va como "00000" y `dateTimeTransaction` en microsegundos), los dominios que necesita la
  CSP, si el contrato incluye Yape y la URL del SDK de producción.
- Fuera de alcance hasta que un cliente lo pida: carga masiva desde Excel o foto (OCR), comprobantes recurrentes, GRE
  con motivos 08, 09 y 19 (DAM), detracciones 1002–1004, operaciones tributarias en boleta.

## 6. Hallazgos confirmados (para no volver a investigarlos)

| Hallazgo | Fuente |
|---|---|
| Las guías PDF de factura y boleta son de 2017; manda el Excel de reglas de validación | Guías descargadas el 11/11/2026 |
| Los XSL de validación son de 2022: apoyo, sin las reglas 2026–2027 | Página de guías y manuales |
| SUNAT postergó al 01/01/2027 código de producto (ERR-3496), notas y resumen diario | Hoja "Control de Cambios" |
| El Excel de reglas trae el Anexo 8 completo en su hoja "Catálogos" | Excel del 26.08.2026 |
| Forma de pago obligatoria en factura; no existe en boleta | Hojas Factura2_0 y Boleta2_0 |
| Tolerancia de ± 1 en casi todas las validaciones de importes | Hoja Factura2_0 |
| Factura de venta interna exige cliente con RUC | ERR-2800 |
| Plazo de factura y nota de crédito: hasta el tercer día calendario siguiente (`Emision:DiasAtrasoMaximo` = 3) | R.S. 000003-2023/SUNAT |
| GRE sin beta remota: validar con SFS; series `TXXX` (remitente) y `VXXX` (transportista) | cpe.sunat.gob.pe/node/122 |
| Boletas: se envían una por una con `sendBill` (B6) | Decisión de la etapa 2 |
| QuestPDF Community: uso comercial con ingresos brutos menores a USD 1 000 000 | questpdf.com/license |
| `LiquidacionPeajesNewBackend` tiene contraseñas y clave JWT en su `appsettings.json`: cambiarlas y sacarlas (proyecto aparte) | Revisión |