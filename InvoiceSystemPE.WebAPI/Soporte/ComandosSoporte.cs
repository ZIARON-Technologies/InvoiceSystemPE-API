using InvoiceSystemPE.Application.Seguridad;

namespace InvoiceSystemPE.WebAPI.Soporte;

/// <summary>
/// Comandos de soporte que se ejecutan en el servidor, sin levantar la API:
/// <code>dotnet run --project InvoiceSystemPE.WebAPI -- soporte restablecer-acceso --correo persona@empresa.pe --ticket T-123</code>
/// Requieren acceso al servidor y a su configuración (cadena de conexión), así que solo los usa el equipo de
/// operaciones, siguiendo <c>docs/SOPORTE-RECUPERACION.md</c>. La contraseña temporal se muestra una sola vez.
/// </summary>
public static class ComandosSoporte
{
    /// <summary>Primer argumento que activa el modo de soporte.</summary>
    public const string Comando = "soporte";

    /// <summary>Indica si los argumentos piden un comando de soporte.</summary>
    /// <param name="args">Argumentos de la línea de comandos.</param>
    /// <returns><see langword="true"/> si el primero es <see cref="Comando"/>.</returns>
    public static bool EsComando(string[] args)
    {
        return args.Length > 0 && string.Equals(args[0], Comando, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Ejecuta el comando y devuelve el código de salida del proceso.</summary>
    /// <param name="app">Aplicación construida (servicios y configuración).</param>
    /// <param name="args">Argumentos de la línea de comandos.</param>
    /// <returns>0 si terminó bien; 1 si no.</returns>
    public static async Task<int> EjecutarAsync(WebApplication app, string[] args)
    {
        if (args.Length >= 2 && string.Equals(args[1], "inicializar-plataforma", StringComparison.OrdinalIgnoreCase))
        {
            if (!Guid.TryParse(app.Configuration["usuario"], out var usuarioId))
            {
                await Console.Error.WriteLineAsync("Uso: soporte inicializar-plataforma --usuario <id-publico> --ticket <referencia> --operador <identificador>");
                return 1;
            }

            using var inicializacion = app.Services.CreateScope();
            var permisos = inicializacion.ServiceProvider.GetRequiredService<IPermisosPlataformaService>();
            var resultadoInicial = await permisos.InicializarAsync(usuarioId, app.Configuration["ticket"], app.Configuration["operador"]);
            if (!resultadoInicial.Exito)
            {
                await Console.Error.WriteLineAsync(resultadoInicial.Mensaje ?? string.Join(" ", resultadoInicial.Errores.Values));
                return 1;
            }

            Console.WriteLine("Administrador inicial de plataforma asignado. La operación quedó auditada.");
            return 0;
        }

        if (args.Length < 2 || !string.Equals(args[1], "restablecer-acceso", StringComparison.OrdinalIgnoreCase))
        {
            await Console.Error.WriteLineAsync("Uso: soporte restablecer-acceso --correo <correo> --ticket <referencia>");
            return 1;
        }

        var correo = app.Configuration["correo"];
        var ticket = app.Configuration["ticket"];
        using var scope = app.Services.CreateScope();
        var soporte = scope.ServiceProvider.GetRequiredService<ISoporteCuentasService>();
        var resultado = await soporte.RestablecerAccesoAsync(correo, ticket);
        if (!resultado.Exito)
        {
            await Console.Error.WriteLineAsync(resultado.Mensaje ?? string.Join(" ", resultado.Errores.Values));
            return 1;
        }

        Console.WriteLine("Acceso restablecido. Entrega esta contraseña temporal por un canal seguro (se pedirá cambiarla al entrar):");
        Console.WriteLine(resultado.Valor.ClaveTemporal);
        if (resultado.Valor.VerificacionDesactivada)
        {
            Console.WriteLine("La verificación en dos pasos quedó desactivada: recomiéndale volver a activarla.");
        }

        return 0;
    }
}