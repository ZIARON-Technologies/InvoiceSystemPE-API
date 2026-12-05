using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Registra o revoca condiciones de renovación sin ejecutar cobros automáticos.</summary>
public sealed class RenovacionAutorizacionService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioAutorizacionesRenovacion autorizaciones, OpcionesTarjetasPago opciones, TimeProvider reloj)
{
    /// <summary>Mensaje de autorización para la operación.</summary>
    private const string MensajeSoloPropietario = "Solo el propietario puede administrar la renovación.";

    /// <summary>Presenta el enlace y versión de condiciones antes de solicitar su aceptación.</summary>
    public async Task<Resultado<CondicionesRenovacionPublicadas>> CondicionesAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        if (await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken) is null)
        {
            return Resultado<CondicionesRenovacionPublicadas>.Prohibido(MensajeSoloPropietario);
        }

        if (!opciones.RenovacionPublicada())
        {
            return Resultado<CondicionesRenovacionPublicadas>.Conflicto("Las condiciones de renovación aún no están publicadas.");
        }

        return Resultado<CondicionesRenovacionPublicadas>.Ok(new CondicionesRenovacionPublicadas(opciones.VersionCondicionesRenovacion, opciones.UrlCondicionesRenovacion, false, opciones.TextoCondicionesRenovacion, opciones.HuellaCondicionesRenovacion()));
    }

    /// <summary>Consulta las condiciones actualmente aceptadas por el titular.</summary>
    public async Task<Resultado<AutorizacionRenovacionDetalle>> ObtenerAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<AutorizacionRenovacionDetalle>.Prohibido(MensajeSoloPropietario);
        }

        var actual = await autorizaciones.VigenteAsync(cuenta.Value, cancellationToken);
        if (actual is not null && !EvidenciaIntegra(actual))
        {
            return Resultado<AutorizacionRenovacionDetalle>.Conflicto("No se pudo verificar la integridad de las condiciones aceptadas.");
        }

        return Resultado<AutorizacionRenovacionDetalle>.Ok(actual is null ? null : Detalle(actual));
    }

    /// <summary>Guarda condiciones expresas, sin efectuar ni programar un cobro.</summary>
    public async Task<Resultado<AutorizacionRenovacionDetalle>> AutorizarAsync(int empresaId, Guid usuarioId, SolicitudAutorizacionRenovacion solicitud, CancellationToken cancellationToken = default)
    {
        if (solicitud is null || !solicitud.AceptaCondiciones || solicitud.TarjetaId == Guid.Empty || string.IsNullOrWhiteSpace(solicitud.CodigoPlan) || solicitud.CodigoPlan.Length > 30 || !Enum.IsDefined(solicitud.Ciclo) || solicitud.ImporteMaximo <= 0 || solicitud.ImporteMaximo > 9999999999999999.99m || decimal.Round(solicitud.ImporteMaximo, 2) != solicitud.ImporteMaximo || string.IsNullOrWhiteSpace(solicitud.Moneda) || solicitud.Moneda.Length != 3 || string.IsNullOrWhiteSpace(solicitud.VersionCondiciones) || solicitud.VersionCondiciones.Length > 40)
        {
            return Resultado<AutorizacionRenovacionDetalle>.Invalido("condiciones", "Revisa y acepta las condiciones de renovación.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<AutorizacionRenovacionDetalle>.Prohibido(MensajeSoloPropietario);
        }

        if (!opciones.RenovacionPublicada() || !string.Equals(opciones.VersionCondicionesRenovacion, solicitud.VersionCondiciones.Trim(), StringComparison.Ordinal) || !string.Equals(opciones.HuellaCondicionesRenovacion(), solicitud.HuellaCondiciones, StringComparison.Ordinal))
        {
            return Resultado<AutorizacionRenovacionDetalle>.Conflicto("Las condiciones de renovación no están disponibles o han cambiado.");
        }

        var resultado = await autorizaciones.RegistrarAsync(cuenta.Value, solicitud.TarjetaId, usuarioId, solicitud.CodigoPlan.Trim(), solicitud.Ciclo.ToString(), solicitud.ImporteMaximo, solicitud.Moneda.Trim(), solicitud.VersionCondiciones.Trim(), reloj.GetUtcNow().UtcDateTime, Encoding.UTF8.GetBytes(opciones.TextoCondicionesRenovacion), opciones.HuellaCondicionesRenovacion(), opciones.UrlCondicionesRenovacion, cancellationToken);
        return resultado is null ? Resultado<AutorizacionRenovacionDetalle>.Conflicto("La tarjeta, el plan o el importe cambiaron, o ya existe una autorización vigente.") : Resultado<AutorizacionRenovacionDetalle>.Ok(Detalle(resultado));
    }

    /// <summary>Revoca las condiciones para nuevos cobros y conserva el historial.</summary>
    public async Task<Resultado<ResultadoRevocacionRenovacion>> RevocarAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<ResultadoRevocacionRenovacion>.Prohibido(MensajeSoloPropietario);
        }

        var revocada = await autorizaciones.RevocarAsync(cuenta.Value, usuarioId, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return revocada.Revocada ? Resultado<ResultadoRevocacionRenovacion>.Ok(revocada) : Resultado<ResultadoRevocacionRenovacion>.Conflicto("No existe una autorización vigente para revocar.");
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