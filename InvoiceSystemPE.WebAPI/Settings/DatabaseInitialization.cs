using InvoiceSystemPE.Common;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.WebAPI.Settings;

/// <summary>Comprueba al arrancar que la base tenga todas las migraciones aplicadas.</summary>
internal static class DatabaseInitialization
{
    /// <summary>
    /// Avisa en el log si la base de datos no tiene todas las migraciones aplicadas: sin ellas la API arranca, pero
    /// falla en cuanto usa una tabla o columna nueva (por ejemplo, el inicio de sesión responde 500).
    /// </summary>
    /// <param name="app">Valor de entrada 'app'.</param>
    /// <returns>El resultado de la operación.</returns>
    internal static async Task NotifyPendingMigrationsAsync(WebApplication app)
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

            var pendingItems = (await db.Database.GetPendingMigrationsAsync()).ToList();
            if (pendingItems.Count > 0)
            {
                app.Logger.LogError(
                    AppResponseMessages.TechnicalLogs.Message034,
                    string.Join(", ", pendingItems));
            }
        }
        catch (Exception ex)
        {
            app.Logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message035);
        }
    }
}