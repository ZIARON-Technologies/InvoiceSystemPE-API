# Pendientes y dudas por confirmar

Lista única de lo que falta hacer y de lo que hay que **confirmar antes de darlo por cierto**.
Cuando algo se resuelva: marcarlo, anotar la fecha y la fuente, y pasar la conclusión al documento que
corresponda. Última actualización: 19 nov 2026 (Etapa 6 cerrada en lo funcional: las 8 prioridades hechas en local; el envío real de correos pasa a la Etapa 7).

## Orden de prioridad (decisión de Wilmer, 19 nov 2026)

**Primero todo lo funcional; proveedores, infraestructura y pase a producción, en la última instancia.** Las
funcionalidades se implementan completas en código (API, UI, pruebas y documentación) usando las implementaciones
deshabilitadas o locales (`EnvioCorreoDeshabilitado`, `EnvioCorreoCarpetaLocal`, `VerificacionDeshabilitada`,
almacenamiento local). Conectar un proveedor real después debe ser solo agregar su adaptador y su configuración, sin
tocar la lógica.

**Funcional — las 8 prioridades quedaron hechas en local el 19 nov 2026 (cierran la Etapa 6):**

1. ~~K3~~ Confirmar el correo con código (además del enlace) y límite de correos por cuenta y hora
   (`Correo:EnviosPorHora`), además del límite por IP.
2. ~~K5~~ Reautenticación para acciones críticas, avisos de seguridad por correo, auditoría de eventos de seguridad
   ("Actividad reciente") y recuperación por soporte (`docs/SOPORTE-RECUPERACION.md`).
3. ~~E9~~ "Restablecer acceso": contraseña temporal nueva para las personas que administra la cuenta.
4. ~~E14~~ Quitar el acceso es una baja lógica (`EmpresaUsuario.BajaEl`) que conserva el historial; volver a darlo
   reactiva el mismo registro.
5. ~~J2~~ Plantillas de correo HTML + texto por operación (confirmación, recuperación, código, aviso de seguridad,
   comprobante emitido y alerta), incrustadas en Infrastructure; en desarrollo se guardan como `.eml` en una carpeta.
6. ~~K4~~ Flujo completo del celular: verificar con código y usarlo como respaldo del segundo paso. Sin proveedor no se
   ofrece (el adaptador real va con la última instancia).
8. ~~UI~~ Consulta de RUC al registrar la empresa: mensaje claro si falla y aviso si SUNAT lo reporta con baja o no
   habido.

**Etapa 7 (decisión de Wilmer, 19 nov 2026): cierre funcional del MVP.** Backend hecho en local: guía rápida para una
cuenta nueva (`docs/GUIA-RAPIDA.md`), guía canónica de integración pública v1, plantillas documentadas y enlaces
compartibles de comprobantes. Cada enlace contiene un token aleatorio cuyo hash se guarda, vence según
`CompartirComprobantes:MinutosVigencia`, se puede revocar y solo permite la vista mínima/PDF de un comprobante SUNAT
aceptado. Frontend hecho en local: pantalla pública, acciones de crear/copiar/abrir WhatsApp/revocar y landing con
planes del catálogo público. Queda diferida la revisión funcional visual conjunta de las etapas 1 a 6.

**Etapa 8 (decisión de Wilmer, 19 nov 2026): cierre funcional tributario e integraciones.** Implementar GRE
remitente (09) y transportista (31), webhooks, descarga masiva, exportación SIRE, salida/desactivación de empresas,
anticipos, detracciones, retenciones, percepciones y exportación. No entran carga masiva desde Excel/fotografía,
comprobantes recurrentes, soporte/tickets, OCR, CRM, pagos ni proveedores/infrastructura. Alcance técnico en
`docs/ETAPA-8-CONTEXTO.md`.

**Última instancia (cuando Wilmer lo decida, con cuenta, presupuesto y credenciales):** E3/J5 proveedor de correo y
dominio emisor (Azure Communication Services Email recomendado, DNS: TXT, SPF, DKIM y DMARC, remitente
`no-reply@…` e implementación `IEnvioCorreo`); K4 proveedor de verificación por teléfono; J6/D2 Azure (suscripción,
presupuesto y alertas, staging y producción, App Service, Azure SQL, Blob, Key Vault, Application Insights, GitHub
Actions); K7 llaves de Data Protection en la nube; E6 `Jwt:Clave` en Key Vault y dominio común; J7 copias y proxy de
confianza; E11 ubigeos oficiales; J8 pruebas integrales y pase a producción.

## Pruebas integrales al cierre del producto

Por decisión de Wilmer, las pruebas manuales, visuales, beta SUNAT, SQL Server, Key Vault y los flujos integrales
de las etapas 3, 4, 5 y 6 se ejecutarán juntas al finalizar todas las etapas. Cada etapa mantiene la compilación y sus
pruebas automatizadas disponibles, pero la validación completa no bloquea su avance individual.

## A. Para cerrar la Etapa 0

Rama `feature/data-model`. A1–A3 verificados por Wilmer el 11 nov 2026; queda integrar la rama.

| # | Pendiente | Quién | Estado |
|---|---|---|---|
| A1 | Eliminar la base de pruebas y aplicar la única migración base `ModeloInicial`; confirmar tablas y datos semilla | Wilmer | Pendiente: se reinició el historial de migraciones el 17 nov 2026 con el modelo actual, planes y beneficios incluidos |
| A2 | Arrancar la API una vez para que cargue los catálogos y confirmar los conteos: 35 catálogos, 683 códigos y 52 840 códigos de producto | Wilmer | **Hecho (11 nov 2026)**: 35 catálogos, 683 códigos y 52 840 códigos de producto |
| A3 | Probar la **búsqueda de productos por texto** contra SQL Server (usa una función propia de SQL Server que no se puede probar sin él) | Wilmer / Claude | **Hecho (11 nov 2026)**: probada en Swagger (texto con y sin tilde, inicio de código, validación) |
| A4 | Pull request `feature/data-model` → `develop`; al cerrar la etapa, `develop` → `main` | Claude, cuando A1–A3 estén bien | **PR #2 integrado en `develop`** (11 nov 2026). A `main` no se pasa todavía: se espera a que el frontend esté activo y estable para probar lo implementado (el PR #3 se cerró sin integrar) |

Pasos para A1–A3: `docs/MODELO-DATOS.md`, sección 9.

## B. Dudas por confirmar con la norma o con SUNAT

Salieron al revisar los documentos oficiales. Ninguna bloquea la Etapa 0; varias se necesitan para la Etapa 1.

| # | Duda | Por qué importa | Dónde confirmar | Etapa |
|---|---|---|---|---|
| B1 | **Tasa del IGV de 10.5%**: a qué emisores aplica (¿restaurantes, hoteles, MYPE?), desde y hasta cuándo, y cómo se sabe si una empresa está en el padrón | El Excel de reglas acepta 18% y 10.5% según fecha y emisor (ERR-3291, OBS-4439). El cálculo no puede tener el 18% fijo, y afecta de lleno al producto de restaurantes | Ley vigente y página de SUNAT sobre la tasa reducida | 1 |
| B2 | **Boleta por más de S/ 700**: monto vigente a partir del cual hay que identificar al cliente (documento y nombre) | No está en el Excel de reglas: viene del Reglamento de Comprobantes de Pago. Se debe validar por nuestra cuenta | Reglamento de Comprobantes de Pago (RS 007-99/SUNAT y modificatorias) | 1 |
| B3 | **ICBPER** (impuesto a las bolsas plásticas): monto unitario vigente por bolsa | Se informa por ítem como monto fijo, no como porcentaje (OBS-4237). Se usa S/ 0.50 (Ley 30884: escalonado de S/ 0.10 en 2019 a S/ 0.50 desde 2023), configurable en `Emision:IcbperPorBolsa` | Ley 30884 y su reglamento: confirmar que no cambió para 2027 | 1 |
| B4 | **Código de producto SUNAT desde el 01/01/2027**: confirmar que en factura, boleta y notas sigue siendo opcional y que solo se rechaza si se envía y es inválido | Así lo dice el Excel (la validación empieza con "si el tag existe"), pero varias páginas de proveedores lo presentan como obligatorio. Define si el panel lo exige siempre | Comunicados de SUNAT (cpe.sunat.gob.pe/comunicados) cerca de enero de 2027 | 1 |
| B5 | **Catálogo 01, código 25** (documento de atribución): ¿vigente desde el 01/08/2026 o desde el 01/01/2027? | La fila del control de cambios muestra las dos fechas y no figura en la lista de postergados. No afecta al MVP (no emitimos ese documento) | Hoja "Control de Cambios" de la siguiente versión del Excel | — |
| B6 | **Envío de boletas**: ¿individual (`sendBill`), por resumen diario, o ambos? ¿Cuál conviene? | Define el flujo del Worker y los estados. El modelo ya soporta las dos vías. **Etapa 2: se envían una por una con `sendBill`** (el manual de 2015 solo menciona el resumen, pero es la práctica habitual) | Envío a SUNAT beta (`docs/ETAPA-2-CONTEXTO.md`, sección 9) y reglas del resumen diario | 2 |
| B7 | **Ambiente beta de SUNAT**: si acepta un certificado autofirmado | Configurar usuario y clave beta exclusivamente mediante `Sunat:Beta` en user-secrets o Key Vault. Falta ver que SUNAT acepte el certificado autofirmado que genera la API; si no, se configura uno en `Sunat:Beta:Certificado` | Envío a SUNAT beta | 2 |
| B8 | **Plazos de envío** vigentes por tipo de comprobante y plazo para la comunicación de baja. **Factura y nota de crédito: confirmado**, hasta el tercer día calendario siguiente a la emisión (R. S. 000003-2023/SUNAT, vigente desde el 06/01/2023; `Emision:DiasAtrasoMaximo` = 3). Falta confirmar la boleta (hoy se le aplica el mismo plazo) y la comunicación de baja para 2027 | Para las alertas del panel y los reintentos (ERR-2108) | Parámetro 004 del Excel y norma vigente | 2–3 |
| B10 | **Tasa (`cbc:Percent`) en ítems exonerados e inafectos**: hoy se envía `0.00`. La regla ERR-3102 parece admitir cero, pero la redacción es ambigua | Si SUNAT lo rechaza, habría que enviar la tasa vigente (18.00) también en esos ítems | Envío a SUNAT beta | 2 |
| B11 | **Cliente sin identificar en boleta**: se envía tipo `0` y número `-` | Es la práctica habitual, pero no está confirmada contra las reglas | Envío a SUNAT beta | 2 |
| B9 | **Nueva versión de las reglas de validación**: SUNAT puede publicar otra antes de enero de 2027 | La nuestra es del 26.08.2026 | cpe.sunat.gob.pe/guias-y-manuales, revisar en diciembre y enero | Todas |

## C. Hallazgos ya confirmados (para no volver a investigarlos)

- **GRE no tiene beta remota.** La FAQ oficial de SUNAT consultada el 19 nov 2026 indica que el XML debe validarse
  con SFS antes del envío real; la prueba beta integral no cubre GRE. Series SEE: `TXXX` para remitente y `VXXX`
  para transportista. Fuente: <https://cpe.sunat.gob.pe/node/122>.

| Hallazgo | Fuente |
|---|---|
| Las **guías en PDF** de factura y boleta son de 2017 y están desactualizadas (no traen forma de pago, ICBPER ni cambios posteriores). Manda el **Excel de reglas de validación** | Guías descargadas el 11 nov 2026 |
| Los **XSL** de validación son de 2022: sirven de apoyo, pero no incluyen las reglas de 2026–2027 | Página de guías y manuales |
| SUNAT **postergó del 01/08/2026 al 01/01/2027** un grupo de cambios: código de producto (ERR-3496), notas de crédito y débito, resumen diario. Detalle en `docs/CATALOGOS-SUNAT.md` | Hoja "Control de Cambios" del Excel |
| El Excel de reglas trae el **Anexo 8 completo y vigente** en su hoja "Catálogos"; no hay un archivo aparte | Excel del 26.08.2026 |
| La **forma de pago** es obligatoria en factura (contado, o crédito con cuotas) y no existe en boleta | Hojas Factura2_0 y Boleta2_0 |
| Casi todas las validaciones de importes tienen **tolerancia de ± 1** | Hoja Factura2_0 |
| En factura de venta interna el cliente debe tener **RUC** | ERR-2800 |
| Los dos archivos "Listado de observaciones que migran a error" de la página son **idénticos** | Comparación de los archivos |

## D. Pendientes de otras etapas y decisiones abiertas

| # | Pendiente | Cuándo |
|---|---|---|
| D1 | Descargar las guías de nota de crédito, nota de débito y resumen diario, y el PDF de servicios web disponibles. El Manual del programador ya se consultó (12 nov 2026, `docs/ETAPA-2-CONTEXTO.md`, sección 2) | Antes de la Etapa 3 |
| D2 | Crear la suscripción de **Azure** con alerta de presupuesto | Última instancia (decisión de Wilmer, 19 nov 2026) |
| D3 | ¿Agregar al CI una prueba de las migraciones con un SQL Server temporal? Requiere aceptar la licencia de Microsoft del contenedor | Cuando Wilmer lo decida |
| D4 | Panel interno de plataforma para editar catálogos y refrescar la caché. No se expondrá a administradores de empresas: antes debe existir la identidad interna, MFA, auditoría y autorización separada. | Etapa de operaciones internas |
| D5 | Las contraseñas y la clave JWT que están en el `appsettings.json` de `LiquidacionPeajesNewBackend`: cambiarlas y sacarlas del repo (proyecto aparte, pero es un riesgo) | Cuanto antes |

## E. Usuarios y sesión (rama `feature/auth`)

Hecho: registro, inicio y cierre de sesión, renovación con cookie HttpOnly, bloqueo por intentos, empresas
del usuario y cambio de empresa, registro y edición de empresas, perfiles con permisos, usuarios por empresa
(con contraseña temporal), Mi perfil, clientes y ubigeos (ver README, "Inicio de sesión").

| # | Pendiente | Cuándo |
|---|---|---|
| E1 | **Verificación del correo al registrarse**: enviar un enlace de un solo uso que active la cuenta al pulsarlo. Hoy la cuenta queda con `CorreoConfirmado = false` y entra igual. La opción no secreta `Correo:RequiereConfirmacion` queda en `false` en `appsettings.json`; solo se pondrá en `true` junto con el proveedor de correo, el token con hash y los endpoints/pantalla de confirmación, para no bloquear cuentas sin entrega real. El emisor será una identidad corporativa (`no-reply@dominio`); sus credenciales o API key van únicamente en User Secrets/Key Vault. | Etapa 6: fundamentos locales ahora; entrega real al final con E3 |
| E2 | **Recuperar contraseña**: token de un solo uso (tabla nueva o columnas en `Usuario`, guardando solo el hash), correo con enlace a `/auth/recovery?token=…`, pantalla para la contraseña nueva y revocar todas las sesiones al cambiarla. Hoy `POST /api/auth/recuperar-clave` responde 202 sin enviar nada | Etapa 6: fundamentos locales ahora; entrega real al final con E3 |
| E3 | **Servicio de correo**: elegir proveedor (Azure Communication Services, SendGrid, SMTP de Google Workspace) y plantillas | Última instancia (decisión de Wilmer, 19 nov 2026) |
| E4 | ~~Suscripción de prueba y límites de plan~~ **Implementado en código** (Etapa 4): al registrar una cuenta se crea el plan `PRUEBA` de 30 días; se aplican límites de empresas, usuarios, comprobantes y API. Falta validación integral. | Validación diferida |
| E5 | **Permisos**: hechos con perfiles editables. Falta aplicarlos a los endpoints que vengan (comprobantes, productos, reportes) con `[RequierePermiso]` | Con cada módulo |
| E6 | **Producción**: `Jwt:Clave` en Key Vault; frontend y API en el mismo dominio (o un proxy) para que la cookie de sesión funcione; revisar la duración de las sesiones | Última instancia, con el despliegue |
| E7 | ¿Base de datos aparte para usuarios? Se dejó en la misma base: el usuario se relaciona con cuentas y empresas por clave foránea y todo va en una transacción. Separarla solo tendría sentido si varios productos (por ejemplo Restaurant OS) compartieran un único inicio de sesión de ZIARON | Cuando exista el segundo producto |
| E8 | ~~Consulta de RUC y DNI~~ **Implementada y confirmada en el alta de empresa**: primero se valida localmente y luego se consulta Decolecta con Basic para RUC y DNI. Basic entrega razón social/nombre, estado, condición y dirección/ubigeo necesarios para el formulario. `ConsultaDocumentos:UrlBase` y rutas son configuración; el token queda solo en User Secrets/Key Vault. El endpoint Full se reserva para una ficha tributaria avanzada, si se define. | — |
| E9 | ~~Restablecer una contraseña temporal perdida~~ **Hecho en local (19 nov 2026):** `POST api/seguridad/usuarios/{id}/restablecer-acceso` pide reautenticación, genera otra contraseña temporal que se muestra una vez, obliga a cambiarla, desactiva su verificación en dos pasos y cierra sus sesiones. Solo para personas cuya cuenta pertenece a la cuenta que administra (`PuedeRestablecer`), nunca uno mismo. Avisa por correo a la persona y queda en la auditoría. Para el dueño de una cuenta, soporte (`docs/SOPORTE-RECUPERACION.md`). | Validación integral |
| E10 | Al **editar un perfil**, los permisos nuevos llegan cuando se renueva cada sesión (máximo 15 minutos). Si hiciera falta inmediato, versionar el perfil en el token | Si se pide |
| E12 | **Sesión única** (hecho, pedido de Wilmer): al iniciar sesión se cierran las sesiones de otros navegadores (`Sesion:SesionUnica`, activa por defecto). Quien se queda sin sesión recibe 401 `sesion-reemplazada` en su siguiente acción; la API guarda 10 s si una sesión sigue abierta, así que puede tardar hasta 10 s. Si algún cliente necesita varias sesiones (por ejemplo, la misma persona en la PC y el celular a la vez), decidir si se permite por plan o por usuario | Si se pide |
| E13 | **Varias pestañas** (hecho): todas comparten la sesión y la empresa. Cada llamada lleva la empresa de la pantalla (`X-Empresa`) y la API responde 409 `empresa-cambiada` si no es la de la sesión. Trabajar con dos empresas a la vez, cada una en su pestaña, no se permite a propósito (es la causa de ventas registradas en otra empresa); si se pidiera, haría falta una sesión por pestaña | Si se pide |
| E11 | **Ubigeos**: datos de un repositorio público con datos del INEI (`tools/ubigeo/README.md`). Contrastar con la lista oficial de SUNAT/INEI antes de producción | Última instancia, antes de producción |
| E14 | ~~Desvinculación de empresa~~ **Hecho en local (19 nov 2026):** quitar el acceso marca `EmpresaUsuario.BajaEl` (baja lógica): desaparece de su selector, panel multiempresa y reportes, y sus comprobantes y auditoría se conservan. No se puede retirar al último administrador activo ni a uno mismo. Volver a darle acceso reactiva el mismo registro. Queda pendiente, si se pide, que la propia persona "salga" de una empresa y la desactivación global de una empresa. | Validación integral |

## F. Emisión y envío a SUNAT (Etapa 2, cerrada el 13 nov 2026)

Hecho: series, numeración en transacción, firma, ZIP, cliente SOAP, lectura del CDR, mensajes claros, credenciales
beta, almacenamiento local, endpoints de emisión, reintentos en el Worker, fecha de emisión anterior, factura al
crédito y consulta de RUC/DNI (`docs/ETAPA-2-CONTEXTO.md`). Quedan las verificaciones en beta (F1, F2, F4), que no
bloquean la Etapa 3.

| # | Pendiente | Cuándo |
|---|---|---|
| F1 | **Primera factura y primera boleta aceptadas en beta**: la prueba se hace en la PC de Wilmer, porque el entorno en la nube no llega a SUNAT (`docs/ETAPA-2-CONTEXTO.md`, sección 9). Confirma también B6, B7, B10 y B11 | Wilmer, al revisar la rama |
| F2 | **Algoritmo de la firma y ZIP**: se firma con RSA-SHA1 (ejemplos del manual y Greenter) y el ZIP va sin carpeta `dummy`. Si beta rechaza, cambiar `Sunat:AlgoritmoFirma` a `SHA256` o agregar la carpeta | Con F1 |
| F3 | ~~Comprobante ya registrado (1033)~~ **Hecho en código** (13 nov 2026): ante 1033, en producción se consulta el CDR con `getStatusCdr` en vez de reenviar. Confirmar con SUNAT beta/producción cuando corresponda. | Etapa 3 (`docs/ETAPA-3-CONTEXTO.md`, 4.4) |
| F4 | **Numeración en SQL Server**: `UPDATE … OUTPUT` dentro de la transacción. Las pruebas usan la base en memoria; confirmar con dos emisiones seguidas en SQL Server local que salen F001-1 y F001-2 | Wilmer, con F1 |
| F5 | ~~Credenciales de producción~~ **Implementado en código**: pantalla, validación del PFX y Azure Key Vault. Falta prueba funcional con un Key Vault real y certificado de prueba. | Validación diferida |
| F6 | **Almacenamiento en Azure Blob Storage** en lugar de la carpeta local | Final de la Etapa 6, con suscripción Azure (J6) |
| F7 | ~~Fecha de emisión anterior~~ **Hecho** (13 nov 2026): `DatosEmision.FechaEmision` acepta hasta `Emision:DiasAtrasoMaximo` días atrás (3) y nunca una futura; la hora es la actual. Pendiente solo lo de la boleta en B8 | — |
| F12 | Una fecha de emisión anterior puede dejar un número mayor con una fecha menor que el anterior (por ejemplo, B001-5 del día 10 y B001-6 del día 8). SUNAT no lo rechaza en `sendBill`; revisar si afecta al resumen diario de boletas | Etapa 3 (`docs/ETAPA-3-CONTEXTO.md`, 4.3) |
| F8 | ~~Productos~~ **Implementado**: mantenimiento y selección al emitir. Falta prueba manual integral. | Validación diferida |
| F9 | **IP real detrás del proxy de Azure**: los límites de peticiones sin sesión se cuentan por IP. En App Service la IP del cliente llega en `X-Forwarded-For`; configurar `ForwardedHeaders` (solo con los proxies de confianza) al desplegar | Final de la Etapa 6, con infraestructura real (J7) |
| F10 | **Consulta de RUC y DNI** (`GET /api/clientes/consultar`): primero busca en los clientes de la empresa y luego en Decolecta (antes apis.net.pe). Falta crear la cuenta y poner el token en user-secrets (`ConsultaDocumentos:Token`); sin token solo busca en los clientes registrados. Confirmar con una consulta real los nombres de los campos de la respuesta (el lector acepta `razon_social`/`razonSocial`, `full_name` o nombres y apellidos por separado) y el límite gratuito. Alternativa sin costo para RUC: el padrón reducido de SUNAT (descarga diaria) | Wilmer, al crear la cuenta |
| F11 | ~~Carga masiva de comprobantes desde Excel o fotografía~~ **Descartada para el alcance actual (19 nov 2026):** se implementará únicamente si un cliente la solicita; fotografía requeriría un proveedor OCR. | — |

## G. Etapa 3: notas, baja, resumen diario y PDF

Plan y alcance en `docs/ETAPA-3-CONTEXTO.md`. Dudas a resolver durante la etapa (pasarlas aquí con su fuente al
confirmarlas):

| # | Duda | Dónde confirmar |
|---|---|---|
| G1 | Formato de la serie de las notas (¿`F001` o `FC01`?) y si una nota de boleta puede ir por `sendBill` | Hojas NotaCredito2_0 / NotaDebito2_0 y prueba en beta |
| G2 | Plazo de la comunicación de baja y del resumen diario para 2027 (ver B8) | Parámetros del Excel y norma vigente |
| G3 | Códigos de estado de `getStatus` (98 en proceso, 99 con errores, 0 aceptado) y si beta los devuelve igual | Manual del programador y prueba en beta |
| G4 | Contenido exacto del QR y leyendas obligatorias de la representación impresa | Reglamento de Comprobantes de Pago y guías de SUNAT |
| G5 | ~~Licencia de QuestPDF~~ **Resuelto (13 nov 2026)**: Community v3.0 permite uso comercial si la entidad legal tiene ingresos brutos anuales menores a USD 1,000,000 y no es entidad pública ni compañía cotizada. Si deja de ser elegible, adquirir Professional/Enterprise. Fuente oficial: `https://www.questpdf.com/license/community.html`, `https://www.questpdf.com/license/guide.html`. | — |
| G6 | ¿Enviar por resumen diario las boletas que no pasaron con `sendBill`, o solo usarlo para anular? | Decisión de Wilmer |
| G7 | La hoja oficial permite documentos autorizados adicionales en las notas, pero la primera versión solo admite factura (01) y boleta (03) internas y aceptadas. Ampliar solo con modelo, XML y pruebas específicas. | Hojas `NotaCredito2_0` y `NotaDebito2_0`, filas de `BillingReference`, revisadas el 13 nov 2026 |
| G8 | Validar los XML RA y RC generados contra los XSD oficiales y añadir las pruebas automatizadas equivalentes a las de factura/boleta/notas. | Criterio de cierre, `docs/ETAPA-3-CONTEXTO.md`, sección 8 |
| G9 | ~~Motivo de notas en UI~~ **Hecho (13 nov 2026)**: la pantalla carga catálogo 09 para crédito y 10 para débito; exige seleccionar un motivo SUNAT antes de emitir. La validación funcional queda diferida. | — |
| G10 | ~~Documentar endpoints Swagger~~ **Hecho en código (13 nov 2026)**: se completaron comentarios XML de acciones faltantes. La revisión visual de `/swagger` queda diferida junto con pruebas manuales. | — |
| G11 | Capturas de las pantallas nuevas en modo claro, oscuro y 320 px; comprobar que no hay scroll horizontal. | Criterio de cierre, `docs/ETAPA-3-CONTEXTO.md`, sección 8 |

## H. Etapa 4: productos, suscripciones, credenciales y API pública

La implementación quedó cerrada en código el 17 nov 2026; la validación integral se ejecutará junto con el resto
del producto al finalizar las etapas. No se deben considerar estas validaciones como aprobadas hasta documentar su
resultado.

| # | Pendiente | Dónde confirmar |
|---|---|---|
| H1 | Recrear la base local con `ModeloInicial`, dar de alta una cuenta y crear su suscripción `PRUEBA`. | Validación integral / migraciones |
| H2 | Configurar un Key Vault de prueba con identidad autorizada y comprobar el guardado y lectura del PFX y de credenciales SOL sin exponer secretos. | Azure Key Vault de beta |
| H3 | Validar el flujo de API key: creación, visualización única, revocación, vencimiento, aislamiento por empresa y límites de plan. El menú, la ruta y el listado ya rechazan planes sin API pública; falta la validación integral. | Swagger público y cliente Postman |
| H4 | Probar productos y su selección al emitir en modo claro, oscuro y de 320 px a 4K; obtener las capturas de cierre. | Validación visual integral |
| H5 | Confirmar la política comercial definitiva de planes, pasarela de pago y renovación antes de producción. | Decisión de producto, etapa posterior |

## I. Comercial, cobros y operaciones internas

El diseño aprobado está en `docs/MODELO-COMERCIAL.md`. La suscripción pertenece a la cuenta cliente; el
El plan inicial permite hasta tres empresas y no API pública. Empresas, usuarios, capacidad de emisión y API se podrán vender
como complementos sin modificar el código de un plan.

| # | Pendiente | Cuándo |
|---|---|---|
| I1 | Modelar complementos, contratos personalizados, promociones, cupones, créditos y cotizaciones con historial inmutable. | Etapa de pagos/CRM |
| I2 | Implementar el panel interno de ZIARON para soporte/comercial/finanzas, separado de las cuentas cliente y con MFA/auditoría. | Antes de habilitar descuentos o cotizaciones |
| I3 | Elegir pasarela para tarjeta, billeteras y código de pago; validar webhooks firmados e idempotencia. | Etapa de pagos |
| I4 | Definir política comercial final: precio, impuestos, renovación, prorrateo, reembolsos, combinabilidad de promociones y referidos. | Antes de producción |

## J. Etapa 6: correo, despliegue y seguridad operativa

El alcance, orden y dependencias están en `docs/ETAPA-6-CONTEXTO.md`. Por decisión de Wilmer, los recursos que
requieren suscripción Azure, dominio, proveedor de correo o gasto se implementan al final de esta etapa, no antes.

| # | Pendiente | Cuándo |
|---|---|---|
| J1 | ~~Implementar localmente confirmación de correo y recuperación de contraseña~~ **Hecho y validado localmente (18 nov 2026):** token de un solo uso con hash SHA-256, vencimiento configurable, consumo único, endpoints y pantallas; restablecer revoca todas las sesiones. API: 208 pruebas unitarias y 53 de integración (incluye cuota y no enumeración del endpoint anónimo); UI: 66 pruebas y compilación correctas. La entrega real sigue condicionada a E3/J5. | Validación integral externa diferida |
| J2 | ~~Plantillas de correo~~ **Hecho en local (19 nov 2026):** `IServicioCorreo.EnviarAsync(MensajeCorreo)` con un mensaje por operación (`Domain/Correo`); `PlantillasCorreo` arma asunto, HTML y texto desde `Infrastructure/Correo/Plantillas` (diseño común `base`, campos escapados, enlaces con `#token=`), y `IEnvioCorreo` entrega: `Deshabilitado` (por defecto) o `CarpetaLocal` (solo Development, `.eml` en `%LOCALAPPDATA%/InvoiceSystemPE/correos`). Remitente, URL de la app, soporte y rutas en la sección `Correo`. Comprobante por correo (`POST api/comprobantes/{id}/enviar-correo`, solo aceptados, PDF + XML) y alertas de certificado por vencer (Worker, 30/7/1/0 días, una vez por día). | El envío real, en la Etapa 7 (J5) |
| J3 | **Retirado (19 nov 2026):** no habrá acceso anónimo ni empresa ficticia. El período de prueba comercial solo inicia cuando una persona crea su cuenta y queda sujeto al plan `PRUEBA`. | — |
| J4 | ~~Revisar aislamiento multiempresa, secretos y límites~~ **Revisado (18 nov 2026):** empresa activa derivada del token, permisos por endpoint, filtro EF y prueba de `X-Empresa` ajena; los tokens de correo viajan en fragmento y sus hashes son lo único persistido. Se añadió bloqueo de arranque si se exige confirmar correo sin proveedor activo. La búsqueda estática de archivos versionados no detectó secretos reales; las coincidencias fueron claves de caché, claims y contraseñas ficticias de pruebas. Queda la validación integral de despliegue/proxy (J7). | Validación integral diferida |
| J5 | Elegir proveedor de correo y configurar dominio emisor, secretos y pruebas de entrega. | Última instancia, con credenciales de Wilmer |
| J6 | Provisionar Azure: presupuesto, staging/producción, App Service, Azure SQL, Blob, Key Vault, Application Insights y GitHub Actions. | Última instancia, con suscripción y presupuesto |
| J7 | Configurar copias, restauración comprobada, retención y cabeceras reenviadas solo para proxy de confianza. | Última instancia, con infraestructura real |
| J8 | Pruebas SUNAT beta, Key Vault real, SQL Server, visuales y flujos completos de todas las etapas. | Cierre global del producto |

## K. Seguridad de cuenta y soporte (funcionalidad antes de infraestructura)

| ID | Pendiente | Decisión / fuente | Cuándo |
|---|---|---|---|
| K1 | ~~MFA TOTP opcional~~ **Hecho en local (19 nov 2026):** QR generado en el servidor (QRCoder, sin servicios externos), semilla cifrada con Data Protection, primer código obligatorio, ±1 intervalo, sin reutilizar el mismo intervalo, códigos de recuperación de un solo uso (solo hash), desafío de inicio de sesión (202, sin cookie) con vencimiento e intentos limitados que suman al bloqueo progresivo, regenerar con código y desactivar con contraseña + código. Recuperar la contraseña **no** apaga MFA. Falta probarlo con Microsoft/Google Authenticator reales en la PC de Wilmer. | Pedido de Wilmer (18 nov 2026); RFC 6238 (vectores oficiales en las pruebas) | Validación integral |
| K2 | ~~Centro de seguridad~~ **Hecho en local (19 nov 2026)** en Mi perfil y en la configuración guiada: recomienda sin obligar; muestra correo confirmado (con reenvío del enlace si hay proveedor), MFA, códigos disponibles (aviso con 3 o menos) y celular ("Próximamente"). | Pedido de Wilmer (18 nov 2026) | Validación integral |
| K3 | ~~Código de correo como alternativa al enlace~~ **Hecho en local (19 nov 2026):** recuperar la contraseña y confirmar el correo con un código de 6 dígitos (`CodigoVerificacion`: hash PBKDF2, vigencia e intentos configurables, uno nuevo anula los anteriores, mensaje neutro). Cuota por IP (`LimiteAutenticacion`) y además por cuenta: `Correo:EnviosPorHora` correos (enlaces y códigos) por hora (`Usuario.EnviosCorreo`/`EnviosCorreoDesde`). Iniciar sesión sin confirmar (con `RequiereConfirmacion`) responde 403 `correo-sin-confirmar` y la UI ofrece confirmar con código. | Pedido de Wilmer (18 nov 2026); OWASP | Validación integral |
| K4 | Verificación por teléfono (mensaje de texto, llamada o WhatsApp) solo como respaldo. **Flujo hecho en local (19 nov 2026):** el celular del perfil se normaliza a E.164 (`Telefonos`), se verifica con código (`perfil/seguridad/telefono/codigo` y `/verificar`) y, verificado, sirve de respaldo en el segundo paso (`auth/segundo-factor/telefono`, un envío por desafío). Cambiar el celular quita la verificación. Sin proveedor (`VerificacionDeshabilitada`) no se ofrece nada. **Falta:** el adaptador del proveedor (Twilio Verify u otro, credenciales solo en User Secrets/Key Vault). Nunca será el único factor (SIM swapping). | Pedido de Wilmer (18 nov 2026); riesgo de SIM swapping | Proveedor en la última instancia |
| K5 | ~~Alertas, reautenticación, auditoría y soporte~~ **Hecho en local (19 nov 2026):** `[RequiereReautenticacion]` en perfiles, usuarios, API keys y credenciales SUNAT (403 `reautenticacion-requerida` + `requiereCodigo`; `POST perfil/seguridad/reautenticar` da un token marcado por `SeguridadCuenta:MinutosReautenticacion` minutos; los fallos suman al bloqueo). Avisos por correo (`IAvisosSeguridad`): navegador nuevo, cuenta bloqueada, contraseña cambiada o restablecida, verificación activada/desactivada, códigos nuevos, celular verificado. Auditoría (`IRegistroAuditoria`, acciones `cuenta.*`) y "Actividad reciente" en Mi perfil. Recuperación por soporte con comando de consola y runbook (`docs/SOPORTE-RECUPERACION.md`). | Pedido de Wilmer (18 nov 2026) | Validación integral |
| K7 | **Llaves de Data Protection en la nube:** la semilla TOTP se cifra con Data Protection. En local las llaves viven en el perfil del usuario; al desplegar hay que persistirlas (Blob + Key Vault) para que un reinicio o una segunda instancia no dejen inservibles los MFA activos. **Código listo (20 nov 2026):** `AddProteccionDatos` (API y Worker) usa `ProteccionDatos:UrlBlobLlaves` + `UrlLlaveKeyVault` o `CarpetaLlaves`, y fuera de Development no arranca sin ellas. Falta crear el blob y la llave en Azure (`docs/SEGURIDAD.md`). | Hallazgo (19 nov 2026) | Última instancia, con Azure (J6) |
| K6 | Portal de soporte/tickets/incidencias. Definir si será módulo interno separado antes de modelar datos y permisos. | Pedido de Wilmer (18 nov 2026) | Etapa funcional posterior |
| K8 | ~~Conteo de usuarios del plan~~ **Resuelto (19 nov 2026):** el plan pertenece a la cuenta dueña de la empresa. El consumo cuenta personas distintas que administran la cuenta o tienen un acceso sin baja lógica a cualquiera de sus empresas; una persona invitada a dos empresas de la misma cuenta consume un solo cupo. Al dar o reactivar acceso, si la persona ya consume cupo se permite aunque el plan esté lleno; si no, se valida el límite del dueño. | Decisión de Wilmer (19 nov 2026) | Validación integral |
| K9 | **Respuestas 403 de los filtros:** `[RequiereReautenticacion]` corta antes de `FiltroRespuestaApi`, así que responde `ProblemDetails` con `codigo` (sin el sobre `status/value/errorCode`). El frontend ya lee ambos formatos (`respuesta-api.interceptor`), igual que `sesion-reemplazada`. Unificar si se cambia el contrato. | Hallazgo (19 nov 2026) | Si se unifica el contrato |
| K10 | **Corregido (19 nov 2026):** el Worker no arrancaba en Development por la validación de DI (faltaban Data Protection y las opciones de correo, MFA y seguridad de cuenta). Ahora registra `AddDataProtection()` con el mismo nombre de aplicación que la API y valores por defecto con `TryAddSingleton`. Para que el Worker descifre lo mismo que la API en la nube, ambos deben compartir las llaves (K7). | Hallazgo | — |
| K11 | **Corregido (19 nov 2026):** los enlaces del correo llevan `#token=…`, pero las pantallas de confirmar correo y crear contraseña leían el fragmento completo como token. Ahora se lee con `tokenDelFragmento()` (UI). | Hallazgo | — |

## L. Etapa 8: GRE, webhooks e integraciones (revisión del frontend, 19 nov 2026)

| # | Detalle | Fuente | Cuándo |
|---|---|---|---|
| L1 | ~~XML de la GRE incompleto~~ **Resuelto (20 nov 2026):** `GuiaRemisionXmlBuilder` reescrito según `UBL-DespatchAdvice-2.1.xsd` y `ValidacionesGREv20261106`: hora de emisión, `schemeID` en cada parte, proveedor/comprador por motivo, `TransitPeriod`, partida y llegada con ubigeo y establecimiento, modalidad, transportista con MTC, vehículo, conductor (nombres, apellidos, licencia), M1/L, documentos relacionados y unidades del catálogo. Cinco escenarios validados contra el XSD en las pruebas. **Falta** validarlo con SFS/SUNAT y credenciales reales. | Revisión de `GuiaRemisionXmlBuilder` contra el contrato | Validación con SFS en la Etapa 9 |
| L2 | ~~GRE transportista sin datos del remitente~~ **Resuelto (20 nov 2026):** el contrato recibe `remitente`, `pagadorFlete` (y `pagador` si es un tercero) y `registroMtc`; van al XML (`DespatchParty`, indicador del pagador) y a la UI. | Revisión del contrato | — |
| L3 | **Corregido:** las series de guía no se podían crear (`ReglasSerie` solo aceptaba 01, 03, 07 y 08), así que ninguna GRE se podía registrar. Ahora acepta 09 (`T###`) y 31 (`V###`). | Revisión | — |
| L4 | **Corregido (seguridad):** `ObtenerParaEnviarAsync` ignoraba el filtro de empresa; con el id de una guía de otra empresa se podía enviarla o imprimir su PDF. Ahora respeta el filtro (el Worker lo quita antes de procesar la cola). | Revisión | — |
| L5 | **Corregido:** la clave de idempotencia de la GRE no evitaba duplicados (el índice único hacía fallar el segundo intento con un conflicto). Ahora se devuelve la guía ya registrada con esa clave. | Revisión | — |
| L6 | **Corregido:** validaciones de la GRE según tipo y modalidad (`ReglasGuiaRemision`): motivo del catálogo 20, modalidad 01/02, destinatario, puntos con ubigeo existente, transportista con RUC válido (público), vehículo, conductor y licencia (privado y GRE transportista), fecha no anterior a hoy y peso en KGM o TNE. Antes se aceptaba casi cualquier dato y SUNAT lo rechazaría. | Revisión | — |
| L7 | **Corregido:** las entregas de webhook `Fallida` (sin próximo intento) cumplían el filtro de pendientes y se reintentaban en cada vuelta del Worker para siempre. | Revisión de `PendientesAsync` | — |
| L8 | Agregados para la UI: `GET api/webhooks/eventos`, `GET api/webhooks/{id}/entregas` (historial) y, en el detalle de la GRE, `pesoBruto`, `unidadPeso`, `fechaEnvio`, `tieneXml` y `tieneCdr`. | Frontend de la etapa 8 | — |
| L9 | ~~SIRE en CSV propio~~ **Resuelto (20 nov 2026):** se genera el archivo de reemplazo de la propuesta del RVIE (Anexo 3, R.S. 112-2021/SUNAT): nombre `LE…140400021…12.txt`, campos 1 a 33 separados por `|`, aceptados y anulados (en cero), notas de crédito en negativo. **Por confirmar en la carga real:** si SUNAT exige la barra final en cada línea, si los importes en moneda extranjera van en la moneda original (hoy sí, con el tipo de cambio) y el tratamiento de las boletas sin cliente (hoy campos 11 a 13 vacíos). | Anexo 3 de la R.S. 112-2021/SUNAT; facturalaya.com y misha.pe (nombre del archivo), consultados el 20 nov 2026 | Carga de prueba en SIRE en la Etapa 9 |
| L10 | ~~Detracción, anticipos, percepción, retención y exportación~~ **Resuelto en código (20 nov 2026):** API (cálculo, reglas, XML, PDF, detalle, `GET api/comprobantes/anticipos`) y UI (Emitir, detalle y cuenta de detracciones de la empresa). Ver `docs/ETAPA-8-CONTEXTO.md`. **Fuera de alcance:** detracciones 1002–1004 (transporte de carga y pasajeros, recursos hidrobiológicos) y estas operaciones en la boleta. **Falta** validarlas en beta/SFS. | Hojas "Factura2_0" de las reglas de validación de SUNAT (26.08.2026); ejemplos de GasperSoft.SUNAT | Validación integral (Etapa 9) |
| L11 | **GRE: motivos 08, 09 y 19 no disponibles** (importación, exportación, traslado de mercancía extranjera): exigen DAM o declaración simplificada. La API responde un error claro y la UI no los ofrece. | Decisión de alcance (20 nov 2026) | Si un cliente lo necesita |
| L12 | **Corregido (20 nov 2026):** los errores de listas de la API (`items[0].cantidad`) no llegaban al campo en la UI; `aplicarErroresApi()` ahora los traduce a la ruta de Angular. | Hallazgo | — |

## M. Auditoría de seguridad (20 nov 2026)

Revisión de frontend y backend con pruebas en vivo contra la API en memoria. Lo correcto quedó confirmado (token
obligatorio, `alg:none` rechazado, CORS, cookie, bloqueo por intentos, recuperación neutra, aislamiento entre empresas,
SQL y XSS, sin secretos en el historial, 0 paquetes vulnerables). Detalle de las protecciones en `docs/SEGURIDAD.md`.

| # | Detalle | Fuente | Cuándo |
|---|---|---|---|
| M1 | ~~SSRF en webhooks~~ **Corregido:** se aceptaban URL hacia 169.254.169.254 (metadatos de la nube), 100.64.0.0/10, 0.0.0.0 o nombres que resuelven a 127.0.0.1. Ahora `DireccionesRed` valida el host al guardar y `EnvioWebhooks` vuelve a comprobar la IP resuelta al conectar, sin redirecciones ni proxy. | Prueba en vivo | — |
| M2 | ~~Sin cabeceras de seguridad~~ **Corregido:** `CabecerasSeguridadMiddleware` (nosniff, DENY, no-referrer, Permissions-Policy, COOP, CSP y `no-store` en `/api`), sin `Server: Kestrel` y HSTS fuera de Development. | `curl -I /api/health` | — |
| M3 | ~~Sin límite de tamaño~~ **Corregido:** 1 MB global (`Kestrel:Limits`), 256 KB en el certificado y `.pfx` hasta 100 KB con mensaje claro. | Revisión | — |
| M4 | ~~IP real detrás de un proxy~~ **Corregido en código:** sección `ProxyInverso` (solo proxies o redes confiables). Falta poner las IP reales al desplegar. | Revisión | Despliegue (J7) |
| M5 | **Por decidir (Wilmer):** el registro responde 409 "Ese correo ya tiene una cuenta", lo que permite saber si un correo está registrado. Alternativa: responder siempre igual y avisar por correo al dueño de la cuenta. Se dejó como está hasta que se decida (afecta la facilidad de uso). | Prueba en vivo | Cuando se decida |
| M6 | ~~Llaves de Data Protection~~ Ver K7: código listo, falta Azure. | Revisión | Despliegue |
| M7 | **Hecho:** `[OrigenConfiable]` en `/api/auth` (403 `origen-no-permitido` desde otro sitio); CORS limitado a los métodos y cabeceras del frontend; `Newtonsoft.Json` reemplazado por `System.Text.Json`; carpetas vacías heredadas eliminadas; CI con revisión de paquetes vulnerables (NuGet y npm) y Dependabot en ambos repositorios; frontend sin scripts en línea, listo para una CSP estricta (`InvoiceSystemPE-UI/docs/SEGURIDAD.md`). | Auditoría | — |
