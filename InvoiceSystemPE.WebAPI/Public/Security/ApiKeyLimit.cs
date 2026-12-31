using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.WebAPI.Settings;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Public.Security;

/// <summary>Límite por integración autenticada; complementa el límite previo por IP.</summary>
public sealed class ApiKeyLimit : IDisposable
{
    private readonly PartitionedRateLimiter<HttpContext> _limit;

    /// <summary>Inicializa cuotas por clave usando únicamente identificadores internos autenticados.</summary>
    public ApiKeyLimit(RateLimitOptions options)
    {
        _limit = PartitionedRateLimiter.Create<HttpContext, string>(context => RateLimitPartition.GetFixedWindowLimiter(
            Identifier(context) ?? string.Empty,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = options.IntegrationApiRequestsPerWindow, Window = TimeSpan.FromSeconds(options.WindowSeconds), QueueLimit = 0, AutoReplenishment = true }));
    }

    /// <summary>Rechaza únicamente solicitudes autenticadas que excedan la cuota de su integración.</summary>
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (string.IsNullOrWhiteSpace(Identifier(context)))
        {
            await next(context);
            return;
        }

        using var permission = await _limit.AcquireAsync(context, 1, context.RequestAborted);
        if (!permission.IsAcquired)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            await context.Response.WriteAsJsonAsync(new ApiResponse<object>(false, null, AppResponseMessages.Error.ApiRequestLimit, AppResponseCodes.TooManyRequests, messageCode: AppResponseCodes.Messages.Error.ApiRequestLimit), context.RequestAborted);
            return;
        }

        await next(context);
    }

    /// <summary>Libera los recursos del limitador al detener la aplicación.</summary>
    public void Dispose()
    {
        _limit.Dispose();
    }

    private static string Identifier(HttpContext context)
    {
        return context.User.Identities.FirstOrDefault(x => x.IsAuthenticated && x.AuthenticationType == ApiKeyAuthenticationHandler.Schema)?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}