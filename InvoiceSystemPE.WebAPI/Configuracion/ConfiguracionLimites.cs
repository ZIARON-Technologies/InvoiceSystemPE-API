using InvoiceSystemPE.Infrastructure.Seguridad;
using System.Threading.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Configuracion;

/// <summary>Define la partición y los límites de las solicitudes HTTP.</summary>
internal static class ConfiguracionLimites
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
    /// <returns>El resultado de la operación.</returns>
    internal static string IdentificadorCliente(HttpContext context)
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
    internal static FixedWindowRateLimiterOptions CrearLimitador(int limite, int ventanaSegundos)
    {
        return new()
        {
            PermitLimit = limite,
            Window = TimeSpan.FromSeconds(ventanaSegundos),
            QueueLimit = 0,
            AutoReplenishment = true
        };
    }
}