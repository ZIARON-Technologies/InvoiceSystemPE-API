using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.ServiceCollection;
using InvoiceSystemPE.Documents.ServiceCollection;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.Infrastructure.ServiceCollection;
using InvoiceSystemPE.Sunat.ServiceCollection;
using InvoiceSystemPE.WebAPI.Middleware;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

namespace InvoiceSystemPE.WebAPI
{
    public class Program
    {
        private const string CorsPolicyName = "DefaultCors";

        /// <summary>Límite de peticiones para registro, inicio de sesión y recuperar contraseña (contra fuerza bruta).</summary>
        public const string LimiteAutenticacion = "autenticacion";

        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ----------------------------
            // 🌍 CORS: orígenes permitidos desde configuración (Cors:AllowedOrigins).
            // ----------------------------
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            builder.Services.AddCors(o => o.AddPolicy(CorsPolicyName, policy =>
                policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader().AllowCredentials()));

            // ----------------------------
            // 🧩 Servicios de cada capa (inyección de dependencias)
            // ----------------------------
            builder.Services
                .AddApplicationServices()
                .AddInfrastructureServices(builder.Configuration)
                .AddSunatServices()
                .AddDocumentServices();

            builder.Services.AddSingleton(builder.Configuration.GetSection("Sesion").Get<OpcionesSesion>() ?? new OpcionesSesion());

            // Enumeraciones como texto en el JSON ("Administrador", no 1).
            builder.Services.AddControllers()
                .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            // ----------------------------
            // 🔐 Autenticación: token de acceso JWT (Authorization: Bearer). La clave viene de OpcionesJwt.
            // ----------------------------
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => o.MapInboundClaims = false);
            builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<OpcionesJwt>((o, jwt) => o.TokenValidationParameters = jwt.ParametrosValidacion());
            builder.Services.AddAuthorization();

            // Límite por IP en registro, inicio de sesión y recuperar contraseña: 10 intentos por minuto.
            builder.Services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                o.AddPolicy(LimiteAutenticacion, context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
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
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Token de acceso (accessToken) que devuelve POST /api/auth/iniciar-sesion."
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

            var jwt = app.Services.GetRequiredService<OpcionesJwt>();   // Sin clave fuera de desarrollo, no arranca.
            if (jwt.ClaveTemporal)
            {
                app.Logger.LogWarning("Jwt:Clave no está configurada: se usa una clave temporal. Las sesiones se cierran al reiniciar la API (ver README).");
            }

            await CargarCatalogosAsync(app);

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseMiddleware<ExceptionMiddleware>();   // Manejo centralizado de errores
            app.UseHttpsRedirection();                  // Forzar HTTPS
            app.UseRouting();                           // Enrutamiento
            app.UseCors(CorsPolicyName);                // CORS (antes de auth)
            app.UseRateLimiter();                       // Límite de intentos en autenticación
            app.UseAuthentication();                    // Lee el token de acceso
            app.UseMiddleware<CambioClaveMiddleware>();   // Con contraseña temporal, solo puede cambiarla
            app.UseMiddleware<EmpresaActualMiddleware>(); // Empresa activa según el token
            app.UseAuthorization();                     // [Authorize]
            app.MapControllers();                       // Controladores
            await app.RunAsync();
        }

        /// <summary>
        /// Carga inicial de los catálogos SUNAT en sus tablas maestras (solo agrega lo que falta).
        /// Se activa con <c>Database:CargarCatalogosAlIniciar</c> y requiere la cadena de conexión.
        /// Si falla, la API arranca igual y el error queda en el log.
        /// </summary>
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
    }
}