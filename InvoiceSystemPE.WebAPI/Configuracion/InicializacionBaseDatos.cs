using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.WebAPI.Configuracion;

/// <summary>Comprueba la base de datos e inicializa los catálogos configurados.</summary>
internal static class InicializacionBaseDatos
{
    /// <summary>
    /// Avisa en el log si la base de datos no tiene todas las migraciones aplicadas: sin ellas la API arranca, pero
    /// falla en cuanto usa una tabla o columna nueva (por ejemplo, el inicio de sesión responde 500).
    /// </summary>
    /// <param name="app">Valor de entrada 'app'.</param>
    /// <returns>El resultado de la operación.</returns>
    internal static async Task AvisarMigracionesPendientesAsync(WebApplication app)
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
    internal static async Task CargarCatalogosAsync(WebApplication app)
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