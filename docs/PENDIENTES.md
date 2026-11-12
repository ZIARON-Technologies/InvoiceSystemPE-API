# Pendientes y dudas por confirmar

Lista única de lo que falta hacer y de lo que hay que **confirmar antes de darlo por cierto**.
Cuando algo se resuelva: marcarlo, anotar la fecha y la fuente, y pasar la conclusión al documento que
corresponda. Última actualización: 12 nov 2026.

## A. Para cerrar la Etapa 0

Rama `feature/data-model`. A1–A3 verificados por Wilmer el 11 nov 2026; queda integrar la rama.

| # | Pendiente | Quién | Estado |
|---|---|---|---|
| A1 | Aplicar las migraciones (`ModeloInicial` y `CatalogosSunat`) en SQL Server local y confirmar que se crean las **24 tablas** | Wilmer | **Hecho (11 nov 2026)**: 24 tablas creadas en SQL Server local |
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
| B3 | **ICBPER** (impuesto a las bolsas plásticas): monto unitario vigente por bolsa | Se informa por ítem como monto fijo, no como porcentaje (OBS-4237) | Ley 30884 y su reglamento | 1 |
| B4 | **Código de producto SUNAT desde el 01/01/2027**: confirmar que en factura, boleta y notas sigue siendo opcional y que solo se rechaza si se envía y es inválido | Así lo dice el Excel (la validación empieza con "si el tag existe"), pero varias páginas de proveedores lo presentan como obligatorio. Define si el panel lo exige siempre | Comunicados de SUNAT (cpe.sunat.gob.pe/comunicados) cerca de enero de 2027 | 1 |
| B5 | **Catálogo 01, código 25** (documento de atribución): ¿vigente desde el 01/08/2026 o desde el 01/01/2027? | La fila del control de cambios muestra las dos fechas y no figura en la lista de postergados. No afecta al MVP (no emitimos ese documento) | Hoja "Control de Cambios" de la siguiente versión del Excel | — |
| B6 | **Envío de boletas**: ¿individual (`sendBill`), por resumen diario, o ambos? ¿Cuál conviene? | Define el flujo del Worker y los estados. El modelo ya soporta las dos vías | Manual del programador y reglas del resumen diario | 2 |
| B7 | **Ambiente beta de SUNAT**: usuario de prueba y si acepta certificado autofirmado | Necesario para las primeras pruebas de envío sin usar credenciales reales | Manual del programador (pendiente de descargar) | 2 |
| B8 | **Plazos de envío** vigentes por tipo de comprobante y plazo para la comunicación de baja | Para las alertas del panel y los reintentos (ERR-2108) | Parámetro 004 del Excel y norma vigente | 2–3 |
| B10 | **Tasa (`cbc:Percent`) en ítems exonerados e inafectos**: hoy se envía `0.00`. La regla ERR-3102 parece admitir cero, pero la redacción es ambigua | Si SUNAT lo rechaza, habría que enviar la tasa vigente (18.00) también en esos ítems | Envío a SUNAT beta | 2 |
| B11 | **Cliente sin identificar en boleta**: se envía tipo `0` y número `-` | Es la práctica habitual, pero no está confirmada contra las reglas | Envío a SUNAT beta | 2 |
| B9 | **Nueva versión de las reglas de validación**: SUNAT puede publicar otra antes de enero de 2027 | La nuestra es del 26.08.2026 | cpe.sunat.gob.pe/guias-y-manuales, revisar en diciembre y enero | Todas |

## C. Hallazgos ya confirmados (para no volver a investigarlos)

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
| D1 | Descargar el **Manual del Programador**, las guías de nota de crédito, nota de débito y resumen diario, y el PDF de servicios web disponibles | Antes de las Etapas 2 y 3 |
| D2 | Crear la suscripción de **Azure** con alerta de presupuesto | Antes de la Etapa 6 |
| D3 | ¿Agregar al CI una prueba de las migraciones con un SQL Server temporal? Requiere aceptar la licencia de Microsoft del contenedor | Cuando Wilmer lo decida |
| D4 | Pantalla o endpoint de administración para editar catálogos y refrescar la caché (hoy se edita la tabla y la caché vence sola a los 30 minutos) | Etapa 5 |
| D5 | Las contraseñas y la clave JWT que están en el `appsettings.json` de `LiquidacionPeajesNewBackend`: cambiarlas y sacarlas del repo (proyecto aparte, pero es un riesgo) | Cuanto antes |

## E. Usuarios y sesión (rama `feature/auth`)

Hecho: registro, inicio y cierre de sesión, renovación con cookie HttpOnly, bloqueo por intentos, empresas
del usuario y cambio de empresa, registro y edición de empresas, perfiles con permisos, usuarios por empresa
(con contraseña temporal), Mi perfil, clientes y ubigeos (ver README, "Inicio de sesión").

| # | Pendiente | Cuándo |
|---|---|---|
| E1 | **Verificación del correo al registrarse**: enviar un correo (Gmail u otro) con un código o un enlace que active la cuenta al pulsarlo. Hoy la cuenta queda con `CorreoConfirmado = false` y entra igual. Decidir si sin verificar puede entrar con funciones limitadas o no puede entrar | Al tener el servicio de correo |
| E2 | **Recuperar contraseña**: token de un solo uso (tabla nueva o columnas en `Usuario`, guardando solo el hash), correo con enlace a `/auth/recovery?token=…`, pantalla para la contraseña nueva y revocar todas las sesiones al cambiarla. Hoy `POST /api/auth/recuperar-clave` responde 202 sin enviar nada | Junto con E1 |
| E3 | **Servicio de correo**: elegir proveedor (Azure Communication Services, SendGrid, SMTP de Google Workspace) y plantillas | Antes de E1 |
| E4 | **Suscripción de prueba** al registrar la primera empresa, y límite de empresas y usuarios según el plan (`Plan.MaxEmpresas`, `MaxUsuarios`) | Al definir los planes |
| E5 | **Permisos**: hechos con perfiles editables. Falta aplicarlos a los endpoints que vengan (comprobantes, productos, reportes) con `[RequierePermiso]` | Con cada módulo |
| E6 | **Producción**: `Jwt:Clave` en Key Vault; frontend y API en el mismo dominio (o un proxy) para que la cookie de sesión funcione; revisar la duración de las sesiones | Etapa 6 |
| E7 | ¿Base de datos aparte para usuarios? Se dejó en la misma base: el usuario se relaciona con cuentas y empresas por clave foránea y todo va en una transacción. Separarla solo tendría sentido si varios productos (por ejemplo Restaurant OS) compartieran un único inicio de sesión de ZIARON | Cuando exista el segundo producto |
| E8 | **Consulta de RUC y DNI** para autocompletar empresa y cliente (padrón reducido de SUNAT o un servicio de terceros) | Etapa 5 |
| E9 | **Restablecer una contraseña temporal perdida**: hoy la contraseña temporal se muestra una sola vez al dar el acceso. Si se pierde antes de que la persona entre, no hay forma de generar otra (la cuenta ya existe). Resolver con el correo (E2) o con un botón "Generar nueva contraseña temporal" solo para usuarios que nunca entraron | Junto con E1–E2 |
| E10 | Al **editar un perfil**, los permisos nuevos llegan cuando se renueva cada sesión (máximo 15 minutos). Si hiciera falta inmediato, versionar el perfil en el token | Si se pide |
| E11 | **Ubigeos**: datos de un repositorio público con datos del INEI (`tools/ubigeo/README.md`). Contrastar con la lista oficial de SUNAT/INEI antes de producción | Antes de la Etapa 6 |
