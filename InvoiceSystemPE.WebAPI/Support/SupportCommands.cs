using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.WebAPI.Support;

/// <summary>
/// Comandos de soporte que se ejecutan en el servidor, sin levantar la API:
/// <code>dotnet run --project InvoiceSystemPE.WebAPI -- support reset-access --email persona@empresa.pe --ticket T-123</code>
/// Requieren acceso al servidor y a su configuración (cadena de conexión), así que solo los usa el equipo de
/// operaciones, siguiendo <c>docs/SOPORTE-RECUPERACION.md</c>. La contraseña temporal se muestra una sola vez.
/// </summary>
public static class SupportCommands
{
    /// <summary>Primer argumento que activa el modo de soporte.</summary>
    public const string Command = "support";

    /// <summary>Indica si los argumentos piden un comando de soporte.</summary>
    /// <param name="args">Argumentos de la línea de comandos.</param>
    /// <returns><see langword="true"/> si el primero es <see cref="Command"/>.</returns>
    public static bool IsCommand(string[] args)
    {
        return args.Length > 0 && string.Equals(args[0], Command, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Ejecuta el comando y devuelve el código de salida del proceso.</summary>
    /// <param name="app">Aplicación construida (servicios y configuración).</param>
    /// <param name="args">Argumentos de la línea de comandos.</param>
    /// <returns>0 si terminó bien; 1 si no.</returns>
    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        if (args.Length >= 2 && string.Equals(args[1], "initialize-platform", StringComparison.OrdinalIgnoreCase))
        {
            if (!Guid.TryParse(app.Configuration["user"], out var userId))
            {
                await Console.Error.WriteLineAsync(AppResponseMessages.SupportMessages.Message001);
                return 1;
            }

            using var initialization = app.Services.CreateScope();
            var permissions = initialization.ServiceProvider.GetRequiredService<IPlatformPermissionService>();
            var initialResult = await permissions.InitializeAsync(userId, app.Configuration["ticket"], app.Configuration["operator"]);
            if (!initialResult.Status)
            {
                await Console.Error.WriteLineAsync(initialResult.Message ?? string.Join(" ", initialResult.FieldErrors.Values));
                return 1;
            }

            Console.WriteLine(AppResponseMessages.SupportMessages.Message002);
            return 0;
        }

        if (args.Length < 2 || !string.Equals(args[1], "reset-access", StringComparison.OrdinalIgnoreCase))
        {
            await Console.Error.WriteLineAsync(AppResponseMessages.SupportMessages.Message003);
            return 1;
        }

        var email = app.Configuration["email"];
        var ticket = app.Configuration["ticket"];
        using var scope = app.Services.CreateScope();
        var support = scope.ServiceProvider.GetRequiredService<IAccountSupportService>();
        var result = await support.ResetAccessAsync(email, ticket);
        if (!result.Status)
        {
            await Console.Error.WriteLineAsync(result.Message ?? string.Join(" ", result.FieldErrors.Values));
            return 1;
        }

        Console.WriteLine(AppResponseMessages.SupportMessages.Message004);
        Console.WriteLine(result.Value.TemporaryPassword);
        if (result.Value.DeactivatedVerification)
        {
            Console.WriteLine(AppResponseMessages.SupportMessages.Message005);
        }

        return 0;
    }
}