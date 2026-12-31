using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Registra o revoca condiciones de renovación sin ejecutar cobros automáticos.</summary>
public sealed class RenovacionAutorizacionService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioAutorizacionesRenovacion autorizaciones, OpcionesTarjetasPago opciones, TimeProvider reloj) : IRenovacionAutorizacionService
{
    /// <summary>Mensaje de autorización para la operación.</summary>
    private const string MensajeSoloPropietario = AppResponseMessages.SharedErrors.RenewalOwnerRequired;

    /// <summary>Presenta el enlace y versión de condiciones antes de solicitar su aceptación.</summary>
    public async Task<ApiResponse<CondicionesRenovacionPublicadas>> CondicionesAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        if (await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken) is null)
        {
            return ApiResponse<CondicionesRenovacionPublicadas>.Forbidden(MensajeSoloPropietario, AppResponseCodes.Messages.SharedErrors.RenewalOwnerRequired);
        }

        if (!opciones.RenovacionPublicada())
        {
            return ApiResponse<CondicionesRenovacionPublicadas>.Conflict(AppResponseMessages.BusinessErrors.Conflict142, AppResponseCodes.Messages.BusinessErrors.Conflict142);
        }

        return ApiResponse<CondicionesRenovacionPublicadas>.Ok(new CondicionesRenovacionPublicadas(opciones.VersionCondicionesRenovacion, opciones.UrlCondicionesRenovacion, false, opciones.TextoCondicionesRenovacion, opciones.HuellaCondicionesRenovacion()), AppResponseMessages.EndpointOperations.RenovacionAutorizacionCondiciones, AppResponseCodes.Messages.EndpointOperations.RenovacionAutorizacionCondiciones);
    }

    /// <summary>Consulta las condiciones actualmente aceptadas por el titular.</summary>
    public async Task<ApiResponse<AutorizacionRenovacionDetalle>> ObtenerAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<AutorizacionRenovacionDetalle>.Forbidden(MensajeSoloPropietario, AppResponseCodes.Messages.SharedErrors.RenewalOwnerRequired);
        }

        var actual = await autorizaciones.VigenteAsync(cuenta.Value, cancellationToken);
        if (actual is not null && !EvidenciaIntegra(actual))
        {
            return ApiResponse<AutorizacionRenovacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict143, AppResponseCodes.Messages.BusinessErrors.Conflict143);
        }

        return ApiResponse<AutorizacionRenovacionDetalle>.Ok(actual is null ? null : Detalle(actual), AppResponseMessages.EndpointOperations.RenovacionAutorizacionObtener, AppResponseCodes.Messages.EndpointOperations.RenovacionAutorizacionObtener);
    }

    /// <summary>Guarda condiciones expresas, sin efectuar ni programar un cobro.</summary>
    public async Task<ApiResponse<AutorizacionRenovacionDetalle>> AutorizarAsync(int empresaId, Guid usuarioId, SolicitudAutorizacionRenovacion solicitud, CancellationToken cancellationToken = default)
    {
        if (solicitud is null || !solicitud.AceptaCondiciones || solicitud.TarjetaId == Guid.Empty || string.IsNullOrWhiteSpace(solicitud.CodigoPlan) || solicitud.CodigoPlan.Length > 30 || !Enum.IsDefined(solicitud.Ciclo) || solicitud.ImporteMaximo <= 0 || solicitud.ImporteMaximo > 9999999999999999.99m || decimal.Round(solicitud.ImporteMaximo, 2) != solicitud.ImporteMaximo || string.IsNullOrWhiteSpace(solicitud.Moneda) || solicitud.Moneda.Length != 3 || string.IsNullOrWhiteSpace(solicitud.VersionCondiciones) || solicitud.VersionCondiciones.Length > 40)
        {
            return ApiResponse<AutorizacionRenovacionDetalle>.Invalid("condiciones", AppResponseMessages.BusinessErrors.Validation118, AppResponseCodes.Messages.BusinessErrors.Validation118);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<AutorizacionRenovacionDetalle>.Forbidden(MensajeSoloPropietario, AppResponseCodes.Messages.SharedErrors.RenewalOwnerRequired);
        }

        if (!opciones.RenovacionPublicada() || !string.Equals(opciones.VersionCondicionesRenovacion, solicitud.VersionCondiciones.Trim(), StringComparison.Ordinal) || !string.Equals(opciones.HuellaCondicionesRenovacion(), solicitud.HuellaCondiciones, StringComparison.Ordinal))
        {
            return ApiResponse<AutorizacionRenovacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict144, AppResponseCodes.Messages.BusinessErrors.Conflict144);
        }

        var resultado = await autorizaciones.RegistrarAsync(cuenta.Value, solicitud.TarjetaId, usuarioId, solicitud.CodigoPlan.Trim(), solicitud.Ciclo.ToString(), solicitud.ImporteMaximo, solicitud.Moneda.Trim(), solicitud.VersionCondiciones.Trim(), reloj.GetUtcNow().UtcDateTime, Encoding.UTF8.GetBytes(opciones.TextoCondicionesRenovacion), opciones.HuellaCondicionesRenovacion(), opciones.UrlCondicionesRenovacion, cancellationToken);
        return resultado is null ? ApiResponse<AutorizacionRenovacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict145, AppResponseCodes.Messages.BusinessErrors.Conflict145) : ApiResponse<AutorizacionRenovacionDetalle>.Ok(Detalle(resultado), AppResponseMessages.EndpointOperations.RenovacionAutorizacionAutorizar, AppResponseCodes.Messages.EndpointOperations.RenovacionAutorizacionAutorizar);
    }

    /// <summary>Revoca las condiciones para nuevos cobros y conserva el historial.</summary>
    public async Task<ApiResponse<ResultadoRevocacionRenovacion>> RevocarAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<ResultadoRevocacionRenovacion>.Forbidden(MensajeSoloPropietario, AppResponseCodes.Messages.SharedErrors.RenewalOwnerRequired);
        }

        var revocada = await autorizaciones.RevocarAsync(cuenta.Value, usuarioId, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return revocada.Revocada ? ApiResponse<ResultadoRevocacionRenovacion>.Ok(revocada, AppResponseMessages.EndpointOperations.RenovacionAutorizacionRevocar, AppResponseCodes.Messages.EndpointOperations.RenovacionAutorizacionRevocar) : ApiResponse<ResultadoRevocacionRenovacion>.Conflict(AppResponseMessages.BusinessErrors.Conflict146, AppResponseCodes.Messages.BusinessErrors.Conflict146);
    }

    private async Task<int?> CuentaPropiaAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken)
    {
        return await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken) ? await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) : null;
    }

    private static bool EvidenciaIntegra(AutorizacionRenovacion autorizacion)
    {
        return autorizacion.TextoCondicionesUtf8 is { Length: > 0 } && !string.IsNullOrEmpty(autorizacion.UrlCondiciones)
            && string.Equals(Convert.ToHexString(SHA256.HashData(autorizacion.TextoCondicionesUtf8)), autorizacion.HuellaCondiciones, StringComparison.Ordinal);
    }

    private static AutorizacionRenovacionDetalle Detalle(AutorizacionRenovacion autorizacion)
    {
        return new AutorizacionRenovacionDetalle(autorizacion.IdPublico, autorizacion.TarjetaPago.IdPublico, autorizacion.CodigoPlan, autorizacion.Ciclo, autorizacion.ImporteMaximo, autorizacion.Moneda, autorizacion.VersionCondiciones, autorizacion.AceptadoEl, false, Encoding.UTF8.GetString(autorizacion.TextoCondicionesUtf8), autorizacion.HuellaCondiciones, autorizacion.UrlCondiciones);
    }
}