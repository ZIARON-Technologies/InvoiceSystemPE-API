# Índice de documentación

| Documento | Uso |
|---|---|
| `PENDIENTES.md` | Única lista de decisiones abiertas, validaciones externas y trabajo diferido. |
| `EMISION-SUNAT.md` | Referencia técnica de factura, boleta, notas, baja, resumen diario, PDF, operaciones de la factura y SIRE. |
| `GUIAS-REMISION.md` | Contrato y reglas de la GRE remitente (09) y transportista (31). |
| `COBROS.md` | Suscripciones y cobros: principios, configuración, reglas de seguridad y contratos. |
| `MODELO-DATOS.md` | Modelo actual, migración base y convenciones de persistencia. |
| `MODELO-COMERCIAL.md` | Planes, límites, promociones y decisiones comerciales. |
| `CATALOGOS-SUNAT.md` | Catálogos y cambios regulatorios vigentes desde 2027. |
| `SEGURIDAD.md` | Cabeceras, CORS, CSRF, SSRF, límites de tamaño, proxy inverso y llaves de Data Protection. |
| `AUDITORIA-TRAZABILIDAD.md` | Auditoría de negocio, eventos técnicos y observabilidad. |
| `PLANTILLAS-CORREO.md` | Recursos de correo, marcadores permitidos y seguridad de las plantillas. |
| `SOPORTE-RECUPERACION.md` | Procedimiento controlado de recuperación por soporte. |
| `GUIA-RAPIDA.md` | Orientación inicial para una cuenta y empresa nuevas. |
| `publico/v1/` | Contrato y guía de integración para API keys. |
| `sunat/` | Reglas de validación oficiales resumidas y fuentes normativas (no se editan). |

Solo se agregan documentos operativos o que expliquen una decisión vigente. El avance y lo pendiente van en
`PENDIENTES.md`; no se crean notas de relevo ni contextos por etapa.

## Mensajes y códigos de API

Los textos propios están centralizados en `InvoiceSystemPE.Common/AppResponseMessages/` y sus identificadores en `InvoiceSystemPE.Common/AppResponseCodes/`, con un archivo por categoría (`DocumentNotices.cs`, `Webhook.cs`…) que declara una parte de la clase `static partial`; los nombres siguen siendo `AppResponseMessages.Categoria.Nombre` y `AppResponseCodes.Messages.Categoria.Nombre`. `AppResponseCodes/AppResponseCodes.cs` contiene los códigos HTTP y de contrato y `FindMessageCode`. Los controladores JSON usan `ApiResponseMessage` con el mensaje y el código de su operación; los errores pueden incluir `messageCode` y `messageCodes` por campo, además del `errorCode` existente. Los errores automáticos de lectura y conversión HTTP usan `Error.InvalidData` y `Error.InvalidFieldValue`, sin devolver el contenido recibido. Las alertas del panel incluyen `titleCode` y `messageCode` junto al texto visible. Las leyendas tributarias fijas y las plantillas variables revisadas de los PDF están en `DocumentNotices`, y sus etiquetas principales en `DocumentLabels`; los formatos y textos normativos conservan su contenido. Los identificadores y mensajes recibidos de SUNAT o proveedores no se convierten arbitrariamente en códigos propios. En comprobantes, el código de SUNAT se conserva y la bitácora guarda el texto original disponible, recortado al límite configurado en el código; el mensaje visible puede incluir contexto de reintento. Las descargas, las respuestas 204/205 y las notificaciones de pasarelas mantienen su contrato. Para añadir mensajes, agrega la constante en el archivo de su categoría en ambas carpetas (una categoría nueva lleva un archivo nuevo en cada una, con el mismo nombre) y revisa `ApiResponseFilterTests` y `AppResponseCatalogTests`. En validaciones con valores variables usa `ValidationErrors.SetError` con el código de la regla; evita deducir el identificador del texto ya formateado.
Para localizar un mensaje mostrado por la API, busca su `messageCode` en `AppResponseCodes.Messages` y el identificador equivalente en `AppResponseMessages`; `messageCodes` identifica los errores de cada campo. El `errorCode` conserva el código HTTP o el código de contrato anterior. Si varios textos coinciden, usa siempre el código explícito de la operación: el catálogo no elige uno arbitrariamente. Para mensajes de correo y sus marcadores, consulta `PLANTILLAS-CORREO.md`.