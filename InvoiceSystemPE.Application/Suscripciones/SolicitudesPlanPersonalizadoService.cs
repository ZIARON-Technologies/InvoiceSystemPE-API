using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Registra y consulta las necesidades comerciales del titular de una cuenta.</summary>
public sealed class SolicitudesPlanPersonalizadoService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioSolicitudesPlanPersonalizado solicitudes, TimeProvider reloj)
{
    /// <summary>Registra una solicitud idempotente sin contratar ni cobrar.</summary>
    public async Task<Resultado<SolicitudPlanPersonalizadoDetalle>> RegistrarAsync(int empresaId, Guid usuarioId, SolicitudPlanPersonalizadoEntrada entrada, CancellationToken cancellationToken = default)
    {
        if (entrada is null || entrada.ClaveIdempotencia == Guid.Empty || entrada.Empresas <= 0 || entrada.Usuarios <= 0 || entrada.ComprobantesMensuales <= 0 || entrada.Detalle?.Length > 1000 || entrada.Detalle?.Any(char.IsControl) == true)
        {
            return Resultado<SolicitudPlanPersonalizadoDetalle>.Invalido("solicitud", "Indica cantidades positivas y una descripción válida de hasta 1000 caracteres.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<SolicitudPlanPersonalizadoDetalle>.Prohibido("Solo el propietario puede solicitar una propuesta para la cuenta.");
        }

        var nueva = new SolicitudPlanPersonalizado { CuentaId = cuenta.Value, SolicitadoPor = usuarioId, ClaveIdempotencia = entrada.ClaveIdempotencia, Empresas = entrada.Empresas, Usuarios = entrada.Usuarios, ComprobantesMensuales = entrada.ComprobantesMensuales, RequiereApi = entrada.RequiereApi, Detalle = entrada.Detalle?.Trim(), SolicitadoEl = reloj.GetUtcNow().UtcDateTime };
        var guardada = await solicitudes.RegistrarAsync(nueva, cancellationToken);
        if (guardada is null || guardada.SolicitadoPor != usuarioId || guardada.Empresas != nueva.Empresas || guardada.Usuarios != nueva.Usuarios || guardada.ComprobantesMensuales != nueva.ComprobantesMensuales || guardada.RequiereApi != nueva.RequiereApi || guardada.Detalle != nueva.Detalle)
        {
            return Resultado<SolicitudPlanPersonalizadoDetalle>.Conflicto("La cuenta cambió o la clave de operación ya se utilizó con otros datos.");
        }

        return Resultado<SolicitudPlanPersonalizadoDetalle>.Ok(Mapear(guardada));
    }

    /// <summary>Retira una solicitud sin propuesta aceptada.</summary>
    public async Task<Resultado<bool>> RetirarAsync(int empresaId, Guid usuarioId, Guid solicitudId, CancellationToken cancellationToken = default)
    {
        if (solicitudId == Guid.Empty)
        {
            return Resultado<bool>.Invalido("solicitud", "Indica una solicitud válida.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<bool>.Prohibido("Solo el propietario puede retirar solicitudes de la cuenta.");
        }

        var retirada = await solicitudes.RetirarAsync(cuenta.Value, solicitudId, usuarioId, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return retirada ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("No encontramos la solicitud o ya tiene una propuesta aceptada.");
    }

    /// <summary>Consulta solicitudes de la cuenta por cursor.</summary>
    public async Task<Resultado<IReadOnlyList<SolicitudPlanPersonalizadoDetalle>>> ListarAsync(int empresaId, Guid usuarioId, long antesDe, int limite, CancellationToken cancellationToken = default)
    {
        if (antesDe < 0 || limite is < 1 or > 100)
        {
            return Resultado<IReadOnlyList<SolicitudPlanPersonalizadoDetalle>>.Invalido("paginacion", "Revisa el cursor y el límite de resultados.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<IReadOnlyList<SolicitudPlanPersonalizadoDetalle>>.Prohibido("Solo el propietario puede consultar las solicitudes de la cuenta.");
        }

        var lista = await solicitudes.ListarAsync(cuenta.Value, antesDe, limite, cancellationToken);
        return Resultado<IReadOnlyList<SolicitudPlanPersonalizadoDetalle>>.Ok([.. lista.Select(Mapear)]);
    }

    private async Task<int?> CuentaPropiaAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken)
    {
        return await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken) ? await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) : null;
    }

    private static SolicitudPlanPersonalizadoDetalle Mapear(SolicitudPlanPersonalizado x)
    {
        return new SolicitudPlanPersonalizadoDetalle(x.IdPublico, x.Id, x.Empresas, x.Usuarios, x.ComprobantesMensuales, x.RequiereApi, x.Detalle, x.SolicitadoEl, x.RetiradaEl, x.CerradaEl, x.MotivoCierre);
    }
}