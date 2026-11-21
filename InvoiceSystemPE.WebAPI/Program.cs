using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.ServiceCollection;
using InvoiceSystemPE.Documents.ServiceCollection;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.Infrastructure.ServiceCollection;
using InvoiceSystemPE.Sunat.ServiceCollection;
using InvoiceSystemPE.WebAPI.Configuracion;
using InvoiceSystemPE.WebAPI.Middleware;
using InvoiceSystemPE.WebAPI.Publico.Seguridad;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.WebAPI.Seguridad;
using InvoiceSystemPE.WebAPI.Soporte;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

namespace InvoiceSystemPE.WebAPI
{
    public class Program
    {

        /// <summary>
        /// Define el valor constante CorsPolicyName.
        /// </summary>
        private const string CorsPolicyName = "DefaultCors";

        /// <summary>
        /// Límite de peticiones para registro, inicio de sesión y recuperar contraseña (contra fuerza bruta).
        /// </summary>
        public const string LimiteAutenticacion = "autenticacion";

        /// <summary>
        /// Límite de operaciones que pueden iniciar o reenviar una emisión hacia SUNAT.
        /// </summary>
        public const string LimiteEmision = "emision";

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="args">Valor de entrada 'args'.</param>
        /// <returns>El resultado de la operación.</returns>
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            // Sin "Server: Kestrel" en las respuestas (no revela la tecnología). Límites de tamaño en la sección Kestrel.
            builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);
            // Llaves de Data Protection persistentes y compartidas con el Worker (sección ProteccionDatos).
            builder.Services.AddProteccionDatos(builder.Configuration, builder.Environment);
            builder.Services.AddHsts(o =>
            {
                o.MaxAge = TimeSpan.FromDays(365);
                o.IncludeSubDomains = true;
            });

            // Detrás de un proxy: IP real del cliente y esquema, solo desde proxies conocidos (sección ProxyInverso).
            var proxyInverso = builder.Configuration.GetSection(OpcionesProxyInverso.Seccion).Get<OpcionesProxyInverso>() ?? new OpcionesProxyInverso();
            if (proxyInverso.Habilitado)
            {
                builder.Services.Configure<ForwardedHeadersOptions>(proxyInverso.Aplicar);
            }

            var limites = builder.Configuration.GetSection(OpcionesRateLimit.Seccion).Get<OpcionesRateLimit>()
                ?? throw new InvalidOperationException("Falta la sección RateLimit de configuración.");
            limites.Validar();
            builder.Services.AddSingleton(limites);

            // ----------------------------
            // 🌍 CORS: orígenes permitidos desde configuración (Cors:AllowedOrigins), solo con los métodos y cabeceras
            // que usa el frontend.
            // ----------------------------
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            builder.Services.AddCors(o => o.AddPolicy(CorsPolicyName, policy =>
                policy.WithOrigins(allowedOrigins)
                    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
                    .WithHeaders("Authorization", "Content-Type", "Accept", "X-Empresa")
                    .WithExposedHeaders("Content-Disposition")
                    .SetPreflightMaxAge(TimeSpan.FromMinutes(10))
                    .AllowCredentials()));

            // ----------------------------
            // 🧩 Servicios de cada capa (inyección de dependencias)
            // ----------------------------
            builder.Services
                .AddApplicationServices()
                .AddInfrastructureServices(builder.Configuration)
                .AddSunatServices(builder.Configuration)
                .AddDocumentServices();

            // IP y navegador de cada solicitud, para la auditoría y los avisos de seguridad.
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<IClienteActual, ClienteHttp>();

            var opcionesCorreo = builder.Configuration.GetSection(OpcionesCorreo.Seccion).Get<OpcionesCorreo>() ?? new OpcionesCorreo();
            opcionesCorreo.Validar();
            builder.Services.AddSingleton(opcionesCorreo);
            var seguridadCuenta = builder.Configuration.GetSection(OpcionesSeguridadCuenta.Seccion).Get<OpcionesSeguridadCuenta>()
                ?? throw new InvalidOperationException("Falta la sección SeguridadCuenta de configuración.");
            seguridadCuenta.Validar();
            builder.Services.AddSingleton(seguridadCuenta);
            var opcionesMfa = builder.Configuration.GetSection(OpcionesMfa.Seccion).Get<OpcionesMfa>()
                ?? throw new InvalidOperationException("Falta la sección Mfa de configuración.");
            opcionesMfa.Validar();
            builder.Services.AddSingleton(opcionesMfa);
            builder.Services.AddSingleton(builder.Configuration.GetSection("Sesion").Get<OpcionesSesion>() ?? new OpcionesSesion());
            builder.Services.AddSingleton(builder.Configuration.GetSection(OpcionesEmision.Seccion).Get<OpcionesEmision>() ?? new OpcionesEmision());
            builder.Services.AddSingleton(builder.Configuration.GetSection(OpcionesCompartirComprobantes.Seccion).Get<OpcionesCompartirComprobantes>() ?? new OpcionesCompartirComprobantes());

            // Enumeraciones como texto en el JSON ("Administrador", no 1).
            builder.Services.AddControllers(o => o.Filters.Add<FiltroRespuestaApi>())
                .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            // ----------------------------
            // 🔐 Autenticación: token de acceso JWT (Authorization: Bearer). La clave viene de OpcionesJwt.
            // ----------------------------
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(o => o.MapInboundClaims = false)
                .AddScheme<AuthenticationSchemeOptions, AutenticacionApiKeyHandler>(AutenticacionApiKeyHandler.Esquema, _ => { });
            builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<OpcionesJwt>((o, jwt) => o.TokenValidationParameters = jwt.ParametrosValidacion());
            // Todo endpoint exige un token válido salvo que se marque explícitamente con [AllowAnonymous].
            // Así un controlador nuevo no queda expuesto por olvidar [Authorize].
            builder.Services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .Build());

            // Límite global por usuario autenticado o IP; los flujos críticos agregan su propia cuota.
            builder.Services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => RateLimitPartition.GetFixedWindowLimiter(
                    IdentificadorCliente(context),
                    _ => CrearLimitador(limites.SolicitudesGeneralesPorVentana, limites.VentanaSegundos)));
                o.AddPolicy(LimiteAutenticacion, context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
                    _ => CrearLimitador(limites.IntentosAutenticacionPorVentana, limites.VentanaSegundos)));
                o.AddPolicy(LimiteEmision, context => RateLimitPartition.GetFixedWindowLimiter(
                    IdentificadorCliente(context),
                    _ => CrearLimitador(limites.OperacionesEmisionPorVentana, limites.VentanaSegundos)));
                o.OnRejected = async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.ContentType = "application/problem+json";
                    await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Demasiados intentos seguidos. Espera un minuto y vuelve a intentarlo."
                    }, cancellationToken);
                };
            });

            // ----------------------------
            // 📦 Swagger (documentación de la API), con el botón "Authorize" para probar con el token.
            // ----------------------------
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "InvoiceSystemPE API",
                    Version = "v1",
                    Description = "API de facturación electrónica SUNAT (Perú): facturas, boletas, notas de crédito y débito."
                });
                c.SwaggerDoc("publico-v1", new OpenApiInfo
                {
                    Title = "InvoiceSystemPE API pública",
                    Version = "v1",
                    Description = "API versionada para integradores. Usa la cabecera X-Api-Key; sus contratos se mantienen compatibles dentro de v1."
                });
                // La API interna conserva /api/... y la de integradores nace aislada bajo /api/v1/....
                c.DocInclusionPredicate((documento, descripcion) => documento == "publico-v1"
                    ? descripcion.RelativePath?.StartsWith("api/v1/", StringComparison.OrdinalIgnoreCase) == true
                    : descripcion.RelativePath?.StartsWith("api/v1/", StringComparison.OrdinalIgnoreCase) != true);
                // Descripciones de los comentarios /// (controladores y modelos de Application).
                foreach (var xml in Directory.GetFiles(AppContext.BaseDirectory, "InvoiceSystemPE.*.xml"))
                {
                    c.IncludeXmlComments(xml);
                }

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Token de acceso (accessToken) que devuelve POST /api/auth/iniciar-sesion."
                });
                c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    Name = "X-Api-Key",
                    In = ParameterLocation.Header,
                    Description = "API key de sandbox o producción. Nunca la envíes desde código JavaScript público."
                });
                c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
            });

            // ----------------------------
            // 🚀 Pipeline HTTP
            // ----------------------------
            var app = builder.Build();

            if (ComandosSoporte.EsComando(args))
            {
                // Modo de soporte (línea de comandos): no levanta la API. Ver docs/SOPORTE-RECUPERACION.md.
                Environment.ExitCode = await ComandosSoporte.EjecutarAsync(app, args);
                return;
            }

            var jwt = app.Services.GetRequiredService<OpcionesJwt>();   // Sin clave fuera de desarrollo, no arranca.
            if (jwt.ClaveTemporal)
            {
                app.Logger.LogWarning("Jwt:Clave no está configurada: se usa una clave temporal. Las sesiones se cierran al reiniciar la API (ver README).");
            }

            if (opcionesCorreo.RequiereConfirmacion && !app.Services.GetRequiredService<IServicioCorreo>().Disponible)
            {
                throw new InvalidOperationException("Correo:RequiereConfirmacion requiere configurar un proveedor de correo que entregue los enlaces.");
            }

            await AvisarMigracionesPendientesAsync(app);
            await CargarCatalogosAsync(app);

            if (proxyInverso.Habilitado)
            {
                app.UseForwardedHeaders();              // IP y esquema reales (antes de los límites y la auditoría)
            }

            app.UseMiddleware<CabecerasSeguridadMiddleware>(); // Cabeceras de seguridad en toda respuesta (también Swagger)
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "API interna");
                    c.SwaggerEndpoint("/swagger/publico-v1/swagger.json", "API pública v1");
                });
            }

            app.UseMiddleware<ExceptionMiddleware>();   // Manejo centralizado de errores
            if (!app.Environment.IsDevelopment())
            {
                app.UseHsts();                          // El navegador solo vuelve por HTTPS
            }

            app.UseHttpsRedirection();                  // Forzar HTTPS
            app.UseRouting();                           // Enrutamiento
            app.UseCors(CorsPolicyName);                // CORS (antes de auth)
            app.UseAuthentication();                    // Lee el token de acceso
            app.UseRateLimiter();                       // Cuotas globales y de operaciones sensibles
            app.UseMiddleware<SesionActivaMiddleware>();  // Sesión única: el token deja de servir si se cerró su sesión
            app.UseMiddleware<CambioClaveMiddleware>();   // Con contraseña temporal, solo puede cambiarla
            app.UseMiddleware<EmpresaActualMiddleware>(); // Empresa activa según el token
            app.UseAuthorization();                     // [Authorize]
            app.MapControllers();                       // Controladores
            await app.RunAsync();
        }

        /// <summary>
        /// Avisa en el log si la base de datos no tiene todas las migraciones aplicadas: sin ellas la API arranca, pero
        /// falla en cuanto usa una tabla o columna nueva (por ejemplo, el inicio de sesión responde 500).
        /// </summary>
        /// <param name="app">Valor de entrada 'app'.</param>
        /// <returns>El resultado de la operación.</returns>
        private static async Task AvisarMigracionesPendientesAsync(WebApplication app)
        {
            if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("Default")))
            {
                return;
            }

            try
            {
                using var scope = app.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                if (!db.Database.IsRelational())
                {
                    return;
                }

                var pendientes = (await db.Database.GetPendingMigrationsAsync()).ToList();
                if (pendientes.Count > 0)
                {
                    app.Logger.LogError(
                        "La base de datos no está al día. Migraciones pendientes: {Migraciones}. Ejecuta: dotnet ef database update --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI",
                        string.Join(", ", pendientes));
                }
            }
            catch (Exception ex)
            {
                app.Logger.LogError(ex, "No se pudo revisar si la base de datos tiene las migraciones al día.");
            }
        }

        /// <summary>
        /// Carga inicial de los catálogos SUNAT en sus tablas maestras (solo agrega lo que falta).
        /// Se activa con <c>Database:CargarCatalogosAlIniciar</c> y requiere la cadena de conexión.
        /// Si falla, la API arranca igual y el error queda en el log.
        /// </summary>
        /// <param name="app">Valor de entrada 'app'.</param>
        /// <returns>El resultado de la operación.</returns>
        private static async Task CargarCatalogosAsync(WebApplication app)
        {
            if (!app.Configuration.GetValue<bool>("Database:CargarCatalogosAlIniciar") || string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("Default")))
            {
                return;
            }

            try
            {
                using var scope = app.Services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<CatalogosInitializer>().CargarAsync();
            }
            catch (Exception ex)
            {
                app.Logger.LogError(ex, "No se pudieron cargar los catálogos SUNAT. ¿Se aplicó la migración (dotnet ef database update)?");
            }
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="context">Valor de entrada 'context'.</param>
        /// <returns>El resultado de la operación.</returns>
        private static string IdentificadorCliente(HttpContext context)
        {
            var usuario = context.User.FindFirst(ClaimsSesion.Usuario)?.Value;

            return string.IsNullOrWhiteSpace(usuario)
                ? $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "sin-ip"}"
                : $"usuario:{usuario}";
        }

        /// <summary>
        /// Crea el recurso solicitado.
        /// </summary>
        /// <param name="limite">Valor de entrada 'limite'.</param>
        /// <param name="ventanaSegundos">Valor de entrada 'ventanaSegundos'.</param>
        /// <returns>El resultado de la operación.</returns>
        private static FixedWindowRateLimiterOptions CrearLimitador(int limite, int ventanaSegundos)
        {
            return new()
            {
                PermitLimit = limite,
                Window = TimeSpan.FromSeconds(ventanaSegundos),
                QueueLimit = 0,
                AutoReplenishment = true
            }
            ;
        }
    }
}