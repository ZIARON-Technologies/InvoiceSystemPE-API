using InvoiceSystemPE.Infrastructure.Security;
using System.Threading.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Settings;

/// <summary>Define la partición y los límites de las solicitudes HTTP.</summary>
internal static class LimitSettings
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
    /// <returns>El resultado de la operación.</returns>
    internal static string CustomerIdentifier(HttpContext context)
    {
        var user = context.User.FindFirst(SessionClaims.User)?.Value;

        return string.IsNullOrWhiteSpace(user)
            ? $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "without-ip"}"
            : $"user:{user}";
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="limit">Valor de entrada 'limit'.</param>
    /// <param name="windowSeconds">Valor de entrada 'windowSeconds'.</param>
    /// <returns>El resultado de la operación.</returns>
    internal static FixedWindowRateLimiterOptions CreateLimiter(int limit, int windowSeconds)
    {
        return new()
        {
            PermitLimit = limit,
            Window = TimeSpan.FromSeconds(windowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true
        };
    }
}