using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Valida reglas promocionales antes de guardarlas y auditarlas.</summary>
public sealed class CuponesService(IRepositorioCupones cupones, IRepositorioUsuarios usuarios, TimeProvider reloj) : ICuponesService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<CuponPromocionalDetalle>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return [.. (await cupones.ListarAsync(cancellationToken)).Select(Mapear)];
    }

    /// <inheritdoc />
    public async Task<Resultado<CuponPromocionalDetalle>> CrearAsync(Guid operadorId, SolicitudCuponPromocional solicitud, CancellationToken cancellationToken = default)
    {
        var codigo = solicitud?.Codigo?.Trim().ToUpperInvariant();
        var plan = solicitud?.CodigoPlan?.Trim().ToUpperInvariant();
        if (solicitud is null || string.IsNullOrEmpty(codigo) || codigo.Length > 40 || codigo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || solicitud.Porcentaje <= 0 || solicitud.Porcentaje > 100 || decimal.Round(solicitud.Porcentaje, 2) != solicitud.Porcentaje
            || solicitud.VigenteDesde.Kind != DateTimeKind.Utc || solicitud.VigenteHasta is { } hasta && (hasta.Kind != DateTimeKind.Utc || hasta <= solicitud.VigenteDesde)
            || solicitud.DuracionDias is <= 0 || solicitud.DuracionMeses is <= 0 || solicitud.DuracionDias is not null && solicitud.DuracionMeses is not null
            || solicitud.MaxUsos is <= 0 || solicitud.CuentaIdPublico == Guid.Empty
            || plan is { Length: > 20 } || plan is not null && (plan.Length == 0 || plan.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')))
        {
            return Resultado<CuponPromocionalDetalle>.Invalido("cupon", "Revisa el código, porcentaje, fechas UTC, duración y destinatario.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<CuponPromocionalDetalle>.Prohibido("El operador no está disponible.");
        }

        var cupon = new CuponPromocional { Codigo = codigo, Porcentaje = solicitud.Porcentaje, VigenteDesde = solicitud.VigenteDesde, VigenteHasta = solicitud.VigenteHasta, DuracionDias = solicitud.DuracionDias, DuracionMeses = solicitud.DuracionMeses, MaxUsos = solicitud.MaxUsos };
        var auditoria = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.cupones.crear", Entidad = nameof(CuponPromocional), EntidadId = cupon.IdPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        if (!await cupones.CrearAsync(cupon, plan, solicitud.CuentaIdPublico, auditoria, cancellationToken))
        {
            return Resultado<CuponPromocionalDetalle>.Conflicto("No se pudo crear el cupón. Verifica el permiso, el código, el plan y la cuenta.");
        }

        return Resultado<CuponPromocionalDetalle>.Ok(new CuponPromocionalDetalle(cupon.IdPublico, cupon.Codigo, cupon.Porcentaje, cupon.VigenteDesde, cupon.VigenteHasta, cupon.DuracionDias, cupon.DuracionMeses, cupon.MaxUsos, plan, solicitud.CuentaIdPublico, cupon.Activo, cupon.CreadoEl));
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> DesactivarAsync(Guid operadorId, Guid idPublico, CancellationToken cancellationToken = default)
    {
        if (idPublico == Guid.Empty)
        {
            return Resultado<bool>.Invalido("cupon", "Selecciona un cupón válido.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<bool>.Prohibido("El operador no está disponible.");
        }

        var auditoria = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.cupones.desactivar", Entidad = nameof(CuponPromocional), EntidadId = idPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        return await cupones.DesactivarAsync(idPublico, auditoria, cancellationToken) ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("No se pudo desactivar el cupón. Verifica que exista y que el permiso siga vigente.");
    }

    private static CuponPromocionalDetalle Mapear(CuponPromocional x)
    {
        return new CuponPromocionalDetalle(x.IdPublico, x.Codigo, x.Porcentaje, x.VigenteDesde, x.VigenteHasta, x.DuracionDias, x.DuracionMeses, x.MaxUsos, x.Plan?.Codigo, x.Cuenta?.IdPublico, x.Activo, x.CreadoEl);
    }
}