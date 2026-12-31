using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using System.Reflection;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Monitoring;

/// <summary>Informa la disponibilidad de la aplicación y si sus dependencias responden.</summary>
public sealed class HealthService(TimeProvider clock, IDependencyChecker checker, IExternalServiceChecker externalServices) : IHealthService
{
    /// <summary>Estado cuando la aplicación o todas sus dependencias responden.</summary>
    private const string CorrectStatus = "OK";

    /// <summary>Estado cuando alguna dependencia no responde.</summary>
    private const string AvailableNotStatus = "UNAVAILABLE";

    /// <summary>Código HTTP cuando el servicio todavía no puede atender solicitudes.</summary>
    private const string AvailableNotService = "503";

    /// <summary>
    /// Versión de la aplicación, calculada al compilar a partir de la etiqueta de Git (MinVer), sin los metadatos del
    /// commit (lo que va después de <c>+</c>).
    /// </summary>
    private static readonly string ApplicationVersion = ReadVersion();

    /// <summary>Devuelve el estado y su mensaje de operación.</summary>
    /// <returns>El estado de la aplicación.</returns>
    public ApiResponse<HealthStatus> Get()
    {
        return ApiResponse<HealthStatus>.Ok(new HealthStatus(CorrectStatus, ApplicationVersion, clock.GetUtcNow().UtcDateTime), AppResponseMessages.EndpointOperations.HealthGet, AppResponseCodes.Messages.EndpointOperations.HealthGet);
    }

    /// <summary>
    /// Comprueba las dependencias; responde 503 si alguna no responde. Como un error no lleva <c>value</c>, en ese caso el
    /// detalle de cada dependencia va en <c>metadata</c>.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado de preparación con el detalle de cada dependencia.</returns>
    public async Task<ApiResponse<ReadinessStatus>> GetPreparationAsync(CancellationToken cancellationToken = default)
    {
        var dependencies = await checker.VerifyAsync(cancellationToken);
        var ready = dependencies.All(dependency => dependency.Available);
        var status = new ReadinessStatus(ready ? CorrectStatus : AvailableNotStatus, ApplicationVersion, clock.GetUtcNow().UtcDateTime, dependencies);

        if (ready)
        {
            return ApiResponse<ReadinessStatus>.Ok(status, AppResponseMessages.EndpointOperations.HealthReadyGet, AppResponseCodes.Messages.EndpointOperations.HealthReadyGet);
        }

        return new ApiResponse<ReadinessStatus>(false, null, AppResponseMessages.Availability.ServiceNotReady, AvailableNotService, status, messageCode: AppResponseCodes.Messages.Availability.ServiceNotReady);
    }

    /// <summary>Estado de los servicios externos; informativo, siempre responde 200.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La hora de la comprobación y el estado de cada servicio.</returns>
    public async Task<ApiResponse<ExternalServicesCheck>> GetExternalServicesAsync(CancellationToken cancellationToken = default)
    {
        var status = await externalServices.VerifyAsync(cancellationToken);

        return ApiResponse<ExternalServicesCheck>.Ok(status, AppResponseMessages.EndpointOperations.HealthExternalGet, AppResponseCodes.Messages.EndpointOperations.HealthExternalGet);
    }

    /// <summary>Lee la versión informativa del ensamblado y le quita los metadatos del commit.</summary>
    /// <returns>La versión, por ejemplo <c>0.9.0</c> o <c>0.9.1-alpha.0.3</c>.</returns>
    private static string ReadVersion()
    {
        var version = typeof(HealthService).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty;
        var metadata = version.IndexOf('+', StringComparison.Ordinal);

        return metadata < 0 ? version : version[..metadata];
    }
}