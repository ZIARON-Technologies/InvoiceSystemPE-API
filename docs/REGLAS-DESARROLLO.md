# Reglas propias de InvoiceSystemPE-API

Este repositorio cumple las **reglas globales de ZIARON** (`ziaron-foundation/07-engineering`):
[generales](https://github.com/ZIARON-Technologies/ziaron-foundation/blob/main/07-engineering/development-rules/GENERALES.md),
[.NET](https://github.com/ZIARON-Technologies/ziaron-foundation/blob/main/07-engineering/development-rules/DOTNET.md) y
[SQL](https://github.com/ZIARON-Technologies/ziaron-foundation/blob/main/07-engineering/development-rules/SQL.md), con
el [peer review](https://github.com/ZIARON-Technologies/ziaron-foundation/blob/main/07-engineering/PEER-REVIEW.md) y el
[flujo de Git](https://github.com/ZIARON-Technologies/ziaron-foundation/blob/main/07-engineering/FLUJO-GIT.md) de la
empresa. Aquí solo están las reglas **propias de este producto**, que se suman a las globales. El detalle de cada
convención está en `CLAUDE.md`.

| Código | Regla | Aplica a | Nivel | Verificación |
|---|---|---|---|---|
| ISP-01 | Los casos de uso devuelven `Resultado<T>` / `ApiResponse<T>` y los controladores heredan de `ApiController`. **Excepciones válidas:** descargas de archivos, respuestas 204/205 y notificaciones de pasarelas de pago, que conservan su contrato propio. | Controllers, Application | Obligatoria | IA |
| ISP-02 | Cada endpoint de una empresa lleva `[RequierePermiso(...)]`; uno público, `[AllowAnonymous]` a propósito y con su motivo. Los datos son siempre de la **empresa activa** (`ApiController.EmpresaActual`), nunca de un `empresaId` enviado por el cliente. | Controllers | Obligatoria | IA |
| ISP-03 | Toda entidad de una empresa implementa `IPerteneceAEmpresa`; `IgnoreQueryFilters` solo con el motivo escrito junto a la consulta. | Domain, repositorios | Obligatoria | IA |
| ISP-04 | Textos para el usuario solo en `AppResponseMessages` con su código en `AppResponseCodes`; errores de campo en camelCase. | Application, Controllers | Obligatoria | IA |
| ISP-05 | Códigos SUNAT solo con las constantes de `Codigos.cs` y los catálogos con `ICatalogosSunat` / `IProductosSunat`; códigos de retorno con `CodigosRetornoSunat`. `Catalogs/Data` y `Sunat/Errores/Data` no se editan a mano. | Todo `.cs` | Obligatoria | IA |
| ISP-06 | `FechaEmision` y lo que ve el usuario en hora de Perú (`HoraPeru`); envíos, respuestas y reintentos en UTC. | Application, Domain | Obligatoria | IA |
| ISP-07 | Emisión: el número se toma con `TomarSiguienteNumeroAsync` dentro de la transacción y después de validar; todo envío a SUNAT pasa por `IEnvioComprobantes`. | Emisión | Obligatoria | IA + Persona |
| ISP-08 | Secretos solo con `IAlmacenSecretos` / `ICredencialesSunat`; archivos solo con `IAlmacenamientoArchivos`. | Todo `.cs` | Obligatoria | IA |
| ISP-09 | Correos solo con `IServicioCorreo` y una plantilla en `Correo/Plantillas`; nunca HTML armado en la lógica ni remitentes o URLs en el código. | Todo `.cs` | Obligatoria | IA |
| ISP-10 | Acciones críticas (perfiles, accesos, API keys, credenciales SUNAT) con `[RequiereReautenticacion]` y su evento en `IAvisosSeguridad`. | Controllers, Application | Obligatoria | IA |
| ISP-11 | URLs que vienen de un usuario: validadas con `DireccionesRed.EsHostPublico` y llamadas con `EnvioWebhooks.CrearManejador`. | Todo `.cs` | Obligatoria | IA |
| ISP-12 | Cada endpoint, caso de uso y modelo público documentado (sale en Swagger). | Controllers, modelos | Obligatoria | Auto (CS1591) |
| ISP-13 | Telemetría con `TelemetriaSistema`; nunca cuerpos, cabeceras, texto SQL, tokens ni datos de tarjeta en una traza. | Todo `.cs` | Obligatoria | IA |
