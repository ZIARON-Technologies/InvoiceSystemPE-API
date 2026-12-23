using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.WebAPI.Configuracion;
using InvoiceSystemPE.WebAPI.Respuestas;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Publico.Seguridad;

/// <summary>Límite por integración autenticada; complementa el límite previo por IP.</summary>
public sealed class LimiteApiKey : IDisposable
{
    private readonly PartitionedRateLimiter<HttpContext> _limite;

    /// <summary>Inicializa cuotas por clave usando únicamente identificadores internos autenticados.</summary>
    public LimiteApiKey(OpcionesRateLimit opciones)
    {
        _limite = PartitionedRateLimiter.Create<HttpContext, string>(context => RateLimitPartition.GetFixedWindowLimiter(
            Identificador(context) ?? string.Empty,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = opciones.SolicitudesApiIntegracionPorVentana, Window = TimeSpan.FromSeconds(opciones.VentanaSegundos), QueueLimit = 0, AutoReplenishment = true }));
    }

    /// <summary>Rechaza únicamente solicitudes autenticadas que excedan la cuota de su integración.</summary>
    public async Task InvocarAsync(HttpContext context, RequestDelegate siguiente)
    {
        if (string.IsNullOrWhiteSpace(Identificador(context)))
        {
            await siguiente(context);
            return;
        }

        using var permiso = await _limite.AcquireAsync(context, 1, context.RequestAborted);
        if (!permiso.IsAcquired)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            await context.Response.WriteAsJsonAsync(new ApiResponse<object>(false, null, AppResponseMessages.Error.ApiRequestLimit, AppResponseCodes.TooManyRequests, messageCode: AppResponseCodes.Messages.Error.ApiRequestLimit), context.RequestAborted);
            return;
        }

        await siguiente(context);
    }

    /// <summary>Libera los recursos del limitador al detener la aplicación.</summary>
    public void Dispose()
    {
        _limite.Dispose();
    }

    private static string Identificador(HttpContext context)
    {
        return context.User.Identities.FirstOrDefault(x => x.IsAuthenticated && x.AuthenticationType == AutenticacionApiKeyHandler.Esquema)?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}