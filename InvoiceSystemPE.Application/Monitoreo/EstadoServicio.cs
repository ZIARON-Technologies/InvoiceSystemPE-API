using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using System.Reflection;

namespace InvoiceSystemPE.Application.Monitoreo;

/// <summary>Estado de disponibilidad, versión de la aplicación y hora UTC.</summary>
/// <param name="Status">Siempre <c>OK</c> cuando la aplicación responde.</param>
/// <param name="Version">Versión de la aplicación.</param>
/// <param name="TimestampUtc">Hora UTC del servidor.</param>
public sealed record EstadoServicio(string Status, string Version, DateTime TimestampUtc);

/// <summary>Informa la disponibilidad de la aplicación y si sus dependencias responden.</summary>
public sealed class EstadoServicioService(TimeProvider reloj, IVerificadorDependencias verificador, IVerificadorServiciosExternos serviciosExternos) : IEstadoServicioService
{
    /// <summary>Estado cuando la aplicación o todas sus dependencias responden.</summary>
    private const string EstadoCorrecto = "OK";

    /// <summary>Estado cuando alguna dependencia no responde.</summary>
    private const string EstadoNoDisponible = "NO_DISPONIBLE";

    /// <summary>Código HTTP cuando el servicio todavía no puede atender solicitudes.</summary>
    private const string ServicioNoDisponible = "503";

    /// <summary>
    /// Versión de la aplicación, calculada al compilar a partir de la etiqueta de Git (MinVer), sin los metadatos del
    /// commit (lo que va después de <c>+</c>).
    /// </summary>
    private static readonly string VersionAplicacion = LeerVersion();

    /// <summary>Devuelve el estado y su mensaje de operación.</summary>
    /// <returns>El estado de la aplicación.</returns>
    public ApiResponse<EstadoServicio> Obtener()
    {
        return ApiResponse<EstadoServicio>.Ok(new EstadoServicio(EstadoCorrecto, VersionAplicacion, reloj.GetUtcNow().UtcDateTime), AppResponseMessages.EndpointOperations.HealthGet, AppResponseCodes.Messages.EndpointOperations.HealthGet);
    }

    /// <summary>
    /// Comprueba las dependencias; responde 503 si alguna no responde. Como un error no lleva <c>value</c>, en ese caso el
    /// detalle de cada dependencia va en <c>metadata</c>.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El estado de preparación con el detalle de cada dependencia.</returns>
    public async Task<ApiResponse<EstadoPreparacion>> ObtenerPreparacionAsync(CancellationToken cancellationToken = default)
    {
        var dependencias = await verificador.VerificarAsync(cancellationToken);
        var listo = dependencias.All(dependencia => dependencia.Disponible);
        var estado = new EstadoPreparacion(listo ? EstadoCorrecto : EstadoNoDisponible, VersionAplicacion, reloj.GetUtcNow().UtcDateTime, dependencias);

        if (listo)
        {
            return ApiResponse<EstadoPreparacion>.Ok(estado, AppResponseMessages.EndpointOperations.HealthReadyGet, AppResponseCodes.Messages.EndpointOperations.HealthReadyGet);
        }

        return new ApiResponse<EstadoPreparacion>(false, null, AppResponseMessages.Availability.ServiceNotReady, ServicioNoDisponible, estado, messageCode: AppResponseCodes.Messages.Availability.ServiceNotReady);
    }

    /// <summary>Estado de los servicios externos; informativo, siempre responde 200.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La hora de la comprobación y el estado de cada servicio.</returns>
    public async Task<ApiResponse<ServiciosExternosVerificados>> ObtenerServiciosExternosAsync(CancellationToken cancellationToken = default)
    {
        var estado = await serviciosExternos.VerificarAsync(cancellationToken);

        return ApiResponse<ServiciosExternosVerificados>.Ok(estado, AppResponseMessages.EndpointOperations.HealthExternalGet, AppResponseCodes.Messages.EndpointOperations.HealthExternalGet);
    }

    /// <summary>Lee la versión informativa del ensamblado y le quita los metadatos del commit.</summary>
    /// <returns>La versión, por ejemplo <c>0.9.0</c> o <c>0.9.1-alpha.0.3</c>.</returns>
    private static string LeerVersion()
    {
        var version = typeof(EstadoServicioService).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty;
        var metadatos = version.IndexOf('+', StringComparison.Ordinal);

        return metadatos < 0 ? version : version[..metadatos];
    }
}