using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.ServiceCollection;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Documents.ServiceCollection;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Observabilidad;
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
using Microsoft.OpenApi;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

namespace InvoiceSystemPE.WebAPI;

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
    /// Límite de reportes de errores del navegador (por IP), para que nadie llene la tabla de eventos técnicos.
    /// </summary>
    public const string LimiteErroresCliente = "errores-cliente";

    /// <summary>Evita instanciar el punto de entrada de la aplicación.</summary>
    protected Program()
    {
    }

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
            ?? throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message125);
        limites.Validar();
        builder.Services.AddSingleton(limites);
        builder.Services.AddSingleton<LimiteApiKey>();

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

        // Exportación OpenTelemetry (sección "OpenTelemetry", apagada por defecto). Sin cabeceras, consultas de URL ni
        // excepciones completas; la verificación de salud no genera trazas.
        builder.Services.AddTelemetriaExportable(builder.Configuration, "InvoiceSystemPE.WebAPI",
            t => t.AddAspNetCoreInstrumentation(o =>
            {
                o.RecordException = false;
                o.Filter = context => !context.Request.Path.StartsWithSegments("/api/health");
            }),
            m => m.AddAspNetCoreInstrumentation());

        // IP y navegador de cada solicitud, para la auditoría y los avisos de seguridad.
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<IClienteActual, ClienteHttp>();

        var opcionesCorreo = builder.Configuration.GetSection(OpcionesCorreo.Seccion).Get<OpcionesCorreo>() ?? new OpcionesCorreo();
        opcionesCorreo.Validar();
        builder.Services.AddSingleton(opcionesCorreo);
        var seguridadCuenta = builder.Configuration.GetSection(OpcionesSeguridadCuenta.Seccion).Get<OpcionesSeguridadCuenta>()
            ?? throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message126);
        seguridadCuenta.Validar();
        builder.Services.AddSingleton(seguridadCuenta);
        var opcionesMfa = builder.Configuration.GetSection(OpcionesMfa.Seccion).Get<OpcionesMfa>()
            ?? throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message127);
        opcionesMfa.Validar();
        builder.Services.AddSingleton(opcionesMfa);
        builder.Services.AddSingleton(builder.Configuration.GetSection("Sesion").Get<OpcionesSesion>() ?? new OpcionesSesion());
        builder.Services.AddSingleton(builder.Configuration.GetSection("Prueba").Get<OpcionesPrueba>() ?? new OpcionesPrueba());
        builder.Services.AddSingleton(builder.Configuration.GetSection(OpcionesEmision.Seccion).Get<OpcionesEmision>() ?? new OpcionesEmision());
        builder.Services.AddSingleton(builder.Configuration.GetSection(OpcionesCompartirComprobantes.Seccion).Get<OpcionesCompartirComprobantes>() ?? new OpcionesCompartirComprobantes());

        // Enumeraciones como texto en el JSON ("Administrador", no 1).
        builder.Services.AddControllers(o => o.Filters.Add<ApiResponseFilter>())
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ModelValidationResponseFactory.Create);

        // ----------------------------
        // 🔐 Autenticación: token de acceso JWT (Authorization: Bearer). La clave viene de OpcionesJwt.
        // ----------------------------
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o => o.MapInboundClaims = false)
            .AddScheme<AuthenticationSchemeOptions, AutenticacionApiKeyHandler>(AutenticacionApiKeyHandler.Esquema, _ => { });
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<OpcionesJwt>((o, jwt) => o.TokenValidationParameters = jwt.ParametrosValidacion());
        // Cada endpoint exige un token válido salvo que se marque explícitamente con [AllowAnonymous].
        // Así un controlador nuevo no queda expuesto por olvidar [Authorize].
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme).RequireAuthenticatedUser().Build())
            .AddPolicy(PermisosApiPublica.Consulta, p => p.AddAuthenticationSchemes(AutenticacionApiKeyHandler.Esquema).RequireAuthenticatedUser().RequireClaim(PermisosApiPublica.Claim, PermisosApiPublica.Consulta))
            .AddPolicy(PermisosApiPublica.Emision, p => p.AddAuthenticationSchemes(AutenticacionApiKeyHandler.Esquema).RequireAuthenticatedUser().RequireClaim(PermisosApiPublica.Claim, PermisosApiPublica.Emision));

        // Límite global por usuario autenticado o IP; los flujos críticos agregan su propia cuota.
        builder.Services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => RateLimitPartition.GetFixedWindowLimiter(ConfiguracionLimites.IdentificadorCliente(context), _ => ConfiguracionLimites.CrearLimitador(limites.SolicitudesGeneralesPorVentana, limites.VentanaSegundos)));
            o.AddPolicy(LimiteAutenticacion, context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "sin-ip", _ => ConfiguracionLimites.CrearLimitador(limites.IntentosAutenticacionPorVentana, limites.VentanaSegundos)));
            o.AddPolicy(LimiteEmision, context => RateLimitPartition.GetFixedWindowLimiter(ConfiguracionLimites.IdentificadorCliente(context), _ => ConfiguracionLimites.CrearLimitador(limites.OperacionesEmisionPorVentana, limites.VentanaSegundos)));
            o.AddPolicy(LimiteErroresCliente, context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "sin-ip", _ => ConfiguracionLimites.CrearLimitador(limites.ErroresClientePorVentana, limites.VentanaSegundos)));
            o.OnRejected = async (context, cancellationToken) =>
            {
                await context.HttpContext.Response.WriteAsJsonAsync(new ApiResponse<object>(false, null, AppResponseMessages.Error.TooManyAttempts, AppResponseCodes.TooManyRequests, messageCode: AppResponseCodes.Messages.Error.TooManyAttempts), cancellationToken);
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
                Title = AppResponseMessages.ApiDocumentation.InternalTitle,
                Version = "v1",
                Description = AppResponseMessages.ApiDocumentation.InternalDescription
            });
            c.SwaggerDoc("publico-v1", new OpenApiInfo
            {
                Title = AppResponseMessages.ApiDocumentation.PublicTitle,
                Version = "v1",
                Description = AppResponseMessages.ApiDocumentation.PublicDescription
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
                Description = AppResponseMessages.ApiDocumentation.BearerDescription
            });
            c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                Name = "X-Api-Key",
                In = ParameterLocation.Header,
                Description = AppResponseMessages.ApiDocumentation.ApiKeyDescription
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
            app.Logger.LogWarning(AppResponseMessages.TechnicalLogs.Message039);
        }

        if (opcionesCorreo.RequiereConfirmacion && !app.Services.GetRequiredService<IServicioCorreo>().Disponible)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message128);
        }

        await InicializacionBaseDatos.AvisarMigracionesPendientesAsync(app);
        await InicializacionBaseDatos.CargarCatalogosAsync(app);
        await InicializacionBaseDatos.ActualizarPerfilesAsync(app);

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
                c.SwaggerEndpoint("/swagger/v1/swagger.json", AppResponseMessages.ApiDocumentation.InternalMenu);
                c.SwaggerEndpoint("/swagger/publico-v1/swagger.json", AppResponseMessages.ApiDocumentation.PublicMenu);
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
        app.UseStatusCodePages(async estado =>
        {
            var respuesta = estado.HttpContext.Response;
            var (mensaje, codigoMensaje) = respuesta.StatusCode switch
            {
                StatusCodes.Status401Unauthorized => (AppResponseMessages.PublicApi.AuthenticationRequired, AppResponseCodes.Messages.PublicApi.AuthenticationRequired),
                StatusCodes.Status403Forbidden => (AppResponseMessages.PublicApi.PermissionDenied, AppResponseCodes.Messages.PublicApi.PermissionDenied),
                StatusCodes.Status404NotFound => (AppResponseMessages.Error.RouteNotFound, AppResponseCodes.Messages.Error.RouteNotFound),
                StatusCodes.Status405MethodNotAllowed => (AppResponseMessages.Error.MethodNotAllowed, AppResponseCodes.Messages.Error.MethodNotAllowed),
                _ => (AppResponseMessages.Error.Operation, AppResponseCodes.Messages.Error.Operation)
            };
            await respuesta.WriteAsJsonAsync(new ApiResponse<object>(false, null, mensaje, respuesta.StatusCode.ToString(System.Globalization.CultureInfo.InvariantCulture), messageCode: codigoMensaje), estado.HttpContext.RequestAborted);
        });
        app.UseAuthentication();                    // Lee el token de acceso
        app.UseMiddleware<TrazabilidadSolicitudMiddleware>(); // Duración, solicitudes lentas y accesos denegados
        app.UseRateLimiter();                       // Cuotas globales y de operaciones sensibles
        app.UseMiddleware<SesionActivaMiddleware>();  // Sesión única: el token deja de servir si se cerró su sesión
        app.UseMiddleware<CambioClaveMiddleware>();   // Con contraseña temporal, solo puede cambiarla
        app.UseMiddleware<EmpresaActualMiddleware>(); // Empresa activa según el token
        app.UseAuthorization();                     // [Authorize]
        app.Use(async (context, siguiente) => await context.RequestServices.GetRequiredService<LimiteApiKey>().InvocarAsync(context, siguiente));
        app.MapControllers();                       // Controladores
        await app.RunAsync();
    }

}