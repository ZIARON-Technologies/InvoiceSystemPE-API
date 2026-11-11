using InvoiceSystemPE.Application.ServiceCollection;
using InvoiceSystemPE.Documents.ServiceCollection;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;
using InvoiceSystemPE.Infrastructure.ServiceCollection;
using InvoiceSystemPE.Sunat.ServiceCollection;
using InvoiceSystemPE.WebAPI.Middleware;
using Microsoft.OpenApi;

namespace InvoiceSystemPE.WebAPI
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ----------------------------
            // 🌍 CORS: orígenes permitidos desde configuración (Cors:AllowedOrigins).
            // ----------------------------
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            builder.Services.AddCors(o => o.AddPolicy(CorsPolicyName, policy =>
                policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader()));

            // ----------------------------
            // 🧩 Servicios de cada capa (inyección de dependencias)
            // ----------------------------
            builder.Services
                .AddApplicationServices()
                .AddInfrastructureServices(builder.Configuration)
                .AddSunatServices()
                .AddDocumentServices();

            builder.Services.AddControllers();

            // ----------------------------
            // 📦 Swagger (documentación de la API). La seguridad (JWT y API keys) se agrega en la Etapa 4.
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
            });

            // ----------------------------
            // 🚀 Pipeline HTTP
            // ----------------------------
            var app = builder.Build();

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
            app.MapControllers();                       // Controladores
            await app.RunAsync();
        }

        private const string CorsPolicyName = "DefaultCors";

        /// <summary>
        /// Carga inicial de los catálogos SUNAT en sus tablas maestras (solo agrega lo que falta).
        /// Se activa con <c>Database:CargarCatalogosAlIniciar</c> y requiere la cadena de conexión.
        /// Si falla, la API arranca igual y el error queda en el log.
        /// </summary>
        private static async Task CargarCatalogosAsync(WebApplication app)
        {
            if (!app.Configuration.GetValue<bool>("Database:CargarCatalogosAlIniciar")
                || string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("Default")))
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
