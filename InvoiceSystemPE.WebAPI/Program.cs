using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.ServiceCollection;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Documents.ServiceCollection;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Observability;
using InvoiceSystemPE.Infrastructure.Security;
using InvoiceSystemPE.Infrastructure.ServiceCollection;
using InvoiceSystemPE.Sunat.ServiceCollection;
using InvoiceSystemPE.WebAPI.Settings;
using InvoiceSystemPE.WebAPI.Middleware;
using InvoiceSystemPE.WebAPI.Public.Security;
using InvoiceSystemPE.WebAPI.Responses;
using InvoiceSystemPE.WebAPI.Security;
using InvoiceSystemPE.WebAPI.Support;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using InvoiceSystemPE.WebAPI.Localization;
using InvoiceSystemPE.Application.Localization;

namespace InvoiceSystemPE.WebAPI;

/// <summary>
/// Punto de entrada de la API: configuración de servicios, seguridad y canal HTTP.
/// </summary>
public class Program
{
    /// <summary>
    /// Define el valor constante CorsPolicyName.
    /// </summary>
    private const string CorsPolicyName = "DefaultCors";

    /// <summary>
    /// Límite de peticiones para registro, inicio de sesión y recuperar contraseña (contra fuerza bruta).
    /// </summary>
    public const string AuthenticationLimit = "authentication";

    /// <summary>
    /// Límite de operaciones que pueden iniciar o reenviar una emisión hacia SUNAT.
    /// </summary>
    public const string IssuanceLimit = "issuance";

    /// <summary>
    /// Límite de reportes de errores del navegador (por IP), para que nadie llene la tabla de eventos técnicos.
    /// </summary>
    public const string CustomerErrorLimit = "client-errors";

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
        // Llaves de Data Protection persistentes y compartidas con el Worker (sección DataProtection).
        builder.Services.AddDataProtectionKeys(builder.Configuration, builder.Environment);
        builder.Services.AddHsts(o =>
        {
            o.MaxAge = TimeSpan.FromDays(365);
            o.IncludeSubDomains = true;
        });

        // Detrás de un proxy: IP real del cliente y esquema, solo desde proxies conocidos (sección ProxyInverso).
        var reverseProxy = builder.Configuration.GetSection(ReverseProxyOptions.Section).Get<ReverseProxyOptions>() ?? new ReverseProxyOptions();
        if (reverseProxy.Enabled)
        {
            builder.Services.Configure<ForwardedHeadersOptions>(reverseProxy.Apply);
        }

        var limits = builder.Configuration.GetSection(RateLimitOptions.Section).Get<RateLimitOptions>()
            ?? throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message125);
        limits.Validate();
        builder.Services.AddSingleton(limits);
        builder.Services.AddSingleton<ApiKeyLimit>();

        // ----------------------------
        // 🌍 CORS: orígenes permitidos desde configuración (Cors:AllowedOrigins), solo con los métodos y cabeceras
        // que usa el frontend.
        // ----------------------------
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        builder.Services.AddCors(o => o.AddPolicy(CorsPolicyName, policy =>
            policy.WithOrigins(allowedOrigins)
                .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
                .WithHeaders("Authorization", "Content-Type", "Accept", "Accept-Language", "X-Company")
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
        builder.Services.ExportableTelemetryAdd(builder.Configuration, "InvoiceSystemPE.WebAPI",
            t => t.AddAspNetCoreInstrumentation(o =>
            {
                o.RecordException = false;
                o.Filter = context => !context.Request.Path.StartsWithSegments("/api/health");
            }),
            m => m.AddAspNetCoreInstrumentation());

        // IP y navegador de cada solicitud, para la auditoría y los avisos de seguridad.
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<IRequestLanguage, RequestLanguage>();
        builder.Services.AddScoped<ICurrentClient, HttpCurrentClient>();

        var emailOptions = builder.Configuration.GetSection(EmailOptions.Section).Get<EmailOptions>() ?? new EmailOptions();
        emailOptions.Validate();
        builder.Services.AddSingleton(emailOptions);
        var accountSecurity = builder.Configuration.GetSection(AccountSecurityOptions.Section).Get<AccountSecurityOptions>()
            ?? throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message126);
        accountSecurity.Validate();
        builder.Services.AddSingleton(accountSecurity);
        var mfaOptions = builder.Configuration.GetSection(MfaOptions.Section).Get<MfaOptions>()
            ?? throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message127);
        mfaOptions.Validate();
        builder.Services.AddSingleton(mfaOptions);
        builder.Services.AddSingleton(builder.Configuration.GetSection("Session").Get<UserSessionOptions>() ?? new UserSessionOptions());
        builder.Services.AddSingleton(builder.Configuration.GetSection("Test").Get<TestOptions>() ?? new TestOptions());
        builder.Services.AddSingleton(builder.Configuration.GetSection(IssuanceOptions.Section).Get<IssuanceOptions>() ?? new IssuanceOptions());
        builder.Services.AddSingleton(builder.Configuration.GetSection(DocumentSharingOptions.Section).Get<DocumentSharingOptions>() ?? new DocumentSharingOptions());

        // Enumeraciones como texto en el JSON ("Administrador", no 1).
        builder.Services.AddControllers(o =>
            {
                o.Filters.Add<ApiResponseFilter>();
                o.Filters.Add<LocalizedResponseFilter>();
            })
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ModelValidationResponseFactory.Create);

        // ----------------------------
        // 🔐 Autenticación: token de acceso JWT (Authorization: Bearer). La clave viene de JwtOptions.
        // ----------------------------
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o => o.MapInboundClaims = false)
            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.Schema, _ => { });
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<JwtOptions>((o, jwt) => o.TokenValidationParameters = jwt.ValidationParameters());
        // Cada endpoint exige un token válido salvo que se marque explícitamente con [AllowAnonymous].
        // Así un controlador nuevo no queda expuesto por olvidar [Authorize].
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme).RequireAuthenticatedUser().Build())
            .AddPolicy(PublicApiPermissions.Query, p => p.AddAuthenticationSchemes(ApiKeyAuthenticationHandler.Schema).RequireAuthenticatedUser().RequireClaim(PublicApiPermissions.Claim, PublicApiPermissions.Query))
            .AddPolicy(PublicApiPermissions.Issuance, p => p.AddAuthenticationSchemes(ApiKeyAuthenticationHandler.Schema).RequireAuthenticatedUser().RequireClaim(PublicApiPermissions.Claim, PublicApiPermissions.Issuance));

        // Límite global por usuario autenticado o IP; los flujos críticos agregan su propia cuota.
        builder.Services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => RateLimitPartition.GetFixedWindowLimiter(LimitSettings.CustomerIdentifier(context), _ => LimitSettings.CreateLimiter(limits.GeneralRequestsPerWindow, limits.WindowSeconds)));
            o.AddPolicy(AuthenticationLimit, context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "no-ip", _ => LimitSettings.CreateLimiter(limits.AuthenticationAttemptsPerWindow, limits.WindowSeconds)));
            o.AddPolicy(IssuanceLimit, context => RateLimitPartition.GetFixedWindowLimiter(LimitSettings.CustomerIdentifier(context), _ => LimitSettings.CreateLimiter(limits.IssuanceOperationsPerWindow, limits.WindowSeconds)));
            o.AddPolicy(CustomerErrorLimit, context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "no-ip", _ => LimitSettings.CreateLimiter(limits.ClientErrorsPerWindow, limits.WindowSeconds)));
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
            c.SwaggerDoc("public-v1", new OpenApiInfo
            {
                Title = AppResponseMessages.ApiDocumentation.PublicTitle,
                Version = "v1",
                Description = AppResponseMessages.ApiDocumentation.PublicDescription
            });
            // La API interna conserva /api/... y la de integradores nace aislada bajo /api/v1/....
            c.DocInclusionPredicate((document, description) => document == "public-v1"
                ? description.RelativePath?.StartsWith("api/v1/", StringComparison.OrdinalIgnoreCase) == true
                : description.RelativePath?.StartsWith("api/v1/", StringComparison.OrdinalIgnoreCase) != true);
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

        if (SupportCommands.IsCommand(args))
        {
            // Modo de soporte (línea de comandos): no levanta la API. Ver docs/SOPORTE-RECUPERACION.md.
            Environment.ExitCode = await SupportCommands.RunAsync(app, args);
            return;
        }

        var jwt = app.Services.GetRequiredService<JwtOptions>();   // Sin clave fuera de desarrollo, no arranca.
        if (jwt.TemporaryPassword)
        {
            app.Logger.LogWarning(AppResponseMessages.TechnicalLogs.Message039);
        }

        if (emailOptions.RequiresConfirmation && !app.Services.GetRequiredService<IEmailService>().Available)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message128);
        }

        await DatabaseInitialization.NotifyPendingMigrationsAsync(app);

        if (reverseProxy.Enabled)
        {
            app.UseForwardedHeaders();              // IP y esquema reales (antes de los límites y la auditoría)
        }

        app.UseMiddleware<SecurityHeaderMiddleware>(); // Cabeceras de seguridad en toda respuesta (también Swagger)
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", AppResponseMessages.ApiDocumentation.InternalMenu);
                c.SwaggerEndpoint("/swagger/public-v1/swagger.json", AppResponseMessages.ApiDocumentation.PublicMenu);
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
        app.UseStatusCodePages(async status =>
        {
            var response = status.HttpContext.Response;
            var (message, messageCode) = response.StatusCode switch
            {
                StatusCodes.Status401Unauthorized => (AppResponseMessages.PublicApi.AuthenticationRequired, AppResponseCodes.Messages.PublicApi.AuthenticationRequired),
                StatusCodes.Status403Forbidden => (AppResponseMessages.PublicApi.PermissionDenied, AppResponseCodes.Messages.PublicApi.PermissionDenied),
                StatusCodes.Status404NotFound => (AppResponseMessages.Error.RouteNotFound, AppResponseCodes.Messages.Error.RouteNotFound),
                StatusCodes.Status405MethodNotAllowed => (AppResponseMessages.Error.MethodNotAllowed, AppResponseCodes.Messages.Error.MethodNotAllowed),
                _ => (AppResponseMessages.Error.Operation, AppResponseCodes.Messages.Error.Operation)
            };
            await response.WriteAsJsonAsync(new ApiResponse<object>(false, null, message, response.StatusCode.ToString(System.Globalization.CultureInfo.InvariantCulture), messageCode: messageCode), status.HttpContext.RequestAborted);
        });
        app.UseAuthentication();                    // Lee el token de acceso
        app.UseMiddleware<RequestTraceabilityMiddleware>(); // Duración, solicitudes lentas y accesos denegados
        app.UseRateLimiter();                       // Cuotas globales y de operaciones sensibles
        app.UseMiddleware<ActiveSessionMiddleware>();  // Sesión única: el token deja de servir si se cerró su sesión
        app.UseMiddleware<PasswordChangeMiddleware>();   // Con contraseña temporal, solo puede cambiarla
        app.UseMiddleware<CurrentCompanyMiddleware>(); // Empresa activa según el token
        app.UseAuthorization();                     // [Authorize]
        app.Use(async (context, next) => await context.RequestServices.GetRequiredService<ApiKeyLimit>().InvokeAsync(context, next));
        app.MapControllers();                       // Controladores
        await app.RunAsync();
    }

}