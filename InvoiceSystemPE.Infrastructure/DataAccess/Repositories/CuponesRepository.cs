using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Guarda reglas promocionales y su auditoría sin aplicar descuentos.</summary>
public sealed class CuponesRepository(AppDbContext db, TimeProvider reloj = null) : IRepositorioCupones
{
    /// <inheritdoc />
    public async Task<PromocionPeriodo> ObtenerPromocionPeriodoAsync(int cuentaId, long periodoId, CancellationToken cancellationToken = default)
    {
        var visitados = new HashSet<long>();
        string codigoPlan = null;
        string ciclo = null;
        DateTime? inicioSiguiente = null;
        while (visitados.Add(periodoId))
        {
            var periodo = await db.Set<PeriodoContratado>().AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.Id == periodoId, cancellationToken);
            if (periodo is null || codigoPlan is not null && (periodo.CodigoPlan != codigoPlan || periodo.Ciclo.ToString() != ciclo || periodo.Fin != inicioSiguiente))
            {
                return null;
            }

            codigoPlan ??= periodo.CodigoPlan;
            ciclo ??= periodo.Ciclo.ToString();
            var ordenId = periodo.OrdenCambioSinCobroId;
            if (periodo.PagoVerificadoId is { } pagoId)
            {
                ordenId = await db.Set<PagoVerificado>().AsNoTracking().Where(x => x.Id == pagoId && x.IntentoPago.Orden.CuentaId == cuentaId).Select(x => (long?)x.IntentoPago.OrdenContratacionId).FirstOrDefaultAsync(cancellationToken);
            }
            else if (periodo.VoucherTransferenciaId is { } voucherId)
            {
                ordenId = await db.Set<VoucherTransferencia>().AsNoTracking().Where(x => x.Id == voucherId && x.CuentaId == cuentaId).Select(x => (long?)x.OrdenContratacionId).FirstOrDefaultAsync(cancellationToken);
            }

            if (ordenId is null)
            {
                return null;
            }

            var redencion = await db.Set<RedencionCupon>().AsNoTracking().Include(x => x.Cupon).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.OrdenId == ordenId && x.Estado == EstadoRedencionCupon.Aplicada, cancellationToken);
            if (redencion?.Cupon is not null)
            {
                return new PromocionPeriodo(redencion.Cupon.Codigo, redencion.Porcentaje, redencion.Cupon.DuracionDias, redencion.Cupon.DuracionMeses, periodo.Inicio);
            }

            var orden = await db.Set<OrdenContratacion>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == ordenId && x.CuentaId == cuentaId, cancellationToken);
            if (orden?.CambioAlFinalizar != true || orden.PeriodoOrigenId is null)
            {
                return null;
            }

            inicioSiguiente = periodo.Inicio;
            periodoId = orden.PeriodoOrigenId.Value;
        }

        return null;
    }

    /// <inheritdoc />
    public Task<RedencionCupon> ObtenerReservaAsync(int cuentaId, long ordenId, CancellationToken cancellationToken = default)
    {
        return db.Set<RedencionCupon>().AsNoTracking().Include(x => x.Cupon).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.OrdenId == ordenId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> LiberarReservaAsync(int cuentaId, Guid propietarioId, Guid ordenId, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message031);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var propietario = await db.CuentasUsuarios.AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.Activo && x.Usuario.IdPublico == propietarioId, cancellationToken);
        var cuponId = await db.Set<RedencionCupon>().AsNoTracking().Where(x => x.CuentaId == cuentaId && x.Orden.IdPublico == ordenId).Select(x => (long?)x.CuponId).FirstOrDefaultAsync(cancellationToken);
        if (cuenta is not { Activo: true } || propietario is null || cuponId is null)
        {
            return false;
        }

        var cupon = db.Database.IsSqlServer()
            ? await db.Set<CuponPromocional>().FromSql($"SELECT * FROM [CuponPromocional] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuponId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Set<CuponPromocional>().SingleOrDefaultAsync(x => x.Id == cuponId, cancellationToken);
        var redencion = await db.Set<RedencionCupon>().Include(x => x.Orden).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.CuponId == cuponId && x.Orden.IdPublico == ordenId, cancellationToken);
        if (redencion is not null)
        {
            await db.Entry(redencion).ReloadAsync(cancellationToken);
        }

        if (cupon is null || redencion is null || redencion.Estado == EstadoRedencionCupon.Aplicada
            || await db.Set<IntentoPago>().AnyAsync(x => x.OrdenContratacionId == redencion.OrdenId, cancellationToken)
            || await db.Set<VoucherTransferencia>().AnyAsync(x => x.OrdenContratacionId == redencion.OrdenId && (x.PendienteRevision || x.Aprobado != false), cancellationToken))
        {
            return false;
        }

        if (redencion.Estado == EstadoRedencionCupon.Reservada)
        {
            redencion.Estado = EstadoRedencionCupon.Liberada;
            db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = propietario.UsuarioId, Accion = "suscripcion.cupon.liberar", Entidad = nameof(OrdenContratacion), EntidadId = ordenId.ToString(), Fecha = ahoraUtc });
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (redencion.Estado != EstadoRedencionCupon.Liberada)
        {
            return false;
        }

        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <inheritdoc />
    public async Task<int> LiberarReservasVencidasAsync(DateTime vencidasAntesDe, int maximo, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message031);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var reservas = await db.Set<RedencionCupon>().Include(x => x.Orden)
            .Where(x => x.Estado == EstadoRedencionCupon.Reservada && x.ReservaVenceEl != null && x.ReservaVenceEl < vencidasAntesDe
                && !db.Set<IntentoPago>().Any(i => i.OrdenContratacionId == x.OrdenId && i.Estado != EstadoIntentoPago.CerradoSinPago)
                && !db.Set<VoucherTransferencia>().Any(v => v.OrdenContratacionId == x.OrdenId && (v.PendienteRevision || v.Aprobado != false)))
            .OrderBy(x => x.ReservaVenceEl).ThenBy(x => x.Id)
            .Take(maximo)
            .ToListAsync(cancellationToken);
        foreach (var reserva in reservas)
        {
            reserva.Estado = EstadoRedencionCupon.Liberada;
            db.Auditorias.Add(new Auditoria { CuentaId = reserva.CuentaId, Accion = "suscripcion.cupon.liberar-vencida", Entidad = nameof(OrdenContratacion), EntidadId = reserva.Orden.IdPublico.ToString(), Fecha = ahoraUtc });
        }

        if (reservas.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return reservas.Count;
    }

    /// <inheritdoc />
    public Task<bool> OrdenTieneCuponAsync(long ordenId, CancellationToken cancellationToken = default)
    {
        return db.Set<RedencionCupon>().AnyAsync(x => x.OrdenId == ordenId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<RedencionCupon> ReservarOrdenAsync(SolicitudReservaCupon solicitud, CancellationToken cancellationToken = default)
    {
        if (solicitud is null || solicitud.CuentaId <= 0 || solicitud.PropietarioId == Guid.Empty || solicitud.ClaveIdempotencia == Guid.Empty
            || !Enum.IsDefined(solicitud.Ciclo) || string.IsNullOrWhiteSpace(solicitud.CodigoCupon) || string.IsNullOrWhiteSpace(solicitud.CodigoPlan)
            || solicitud.PrecioEsperado <= 0 || solicitud.DescuentoEsperado < 0 || solicitud.DescuentoEsperado > solicitud.PrecioEsperado)
        {
            return null;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message032);
        }

        // Los bloqueos explícitos de cuenta y cupón duran hasta el commit; el resto de lecturas no toma rangos serializables.
        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {solicitud.CuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == solicitud.CuentaId, cancellationToken);
        var propietario = await db.CuentasUsuarios.AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == solicitud.CuentaId && x.EsPropietario && x.Usuario.Activo && x.Usuario.IdPublico == solicitud.PropietarioId, cancellationToken);
        if (cuenta is not { Activo: true } || propietario is null)
        {
            return null;
        }

        var ordenAnterior = await db.Set<OrdenContratacion>().AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == solicitud.CuentaId && x.ClaveIdempotencia == solicitud.ClaveIdempotencia, cancellationToken);
        if (ordenAnterior is not null)
        {
            var anterior = await db.Set<RedencionCupon>().AsNoTracking().Include(x => x.Cupon).Include(x => x.Orden).FirstOrDefaultAsync(x => x.OrdenId == ordenAnterior.Id, cancellationToken);
            return anterior is not null && anterior.Estado != EstadoRedencionCupon.Liberada && anterior.Cupon.Codigo == solicitud.CodigoCupon
                && anterior.Orden.CodigoPlan == solicitud.CodigoPlan && anterior.Orden.Ciclo == solicitud.Ciclo.ToString()
                && anterior.Orden.Importe + anterior.Descuento == solicitud.PrecioEsperado && anterior.Descuento == solicitud.DescuentoEsperado ? anterior : null;
        }

        var ahora = (reloj ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        var actual = await db.Suscripciones.AsNoTracking().Where(x => x.CuentaId == solicitud.CuentaId && x.FechaInicio <= ahora).OrderByDescending(x => x.FechaInicio).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        var plan = await db.Planes.AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == solicitud.CodigoPlan && x.Activo, cancellationToken);
        var cupon = db.Database.IsSqlServer()
            ? await db.Set<CuponPromocional>().FromSql($"SELECT * FROM [CuponPromocional] WITH (UPDLOCK, HOLDLOCK) WHERE [Codigo] = {solicitud.CodigoCupon}").SingleOrDefaultAsync(cancellationToken)
            : await db.Set<CuponPromocional>().SingleOrDefaultAsync(x => x.Codigo == solicitud.CodigoCupon, cancellationToken);
        if (cupon is not null)
        {
            await db.Entry(cupon).ReloadAsync(cancellationToken);
        }

        var precio = solicitud.Ciclo == CicloFacturacion.Mensual ? plan?.PrecioMensual : plan?.PrecioAnual;
        if (actual?.Estado != EstadoSuscripcion.Prueba || plan is null || precio is null or <= 0 || precio != solicitud.PrecioEsperado
            || cupon is not { Activo: true } || cupon.VigenteDesde > ahora || cupon.VigenteHasta <= ahora || solicitud.ReservaVenceEl <= ahora
            || cupon.CuentaId is not null && cupon.CuentaId != solicitud.CuentaId || cupon.PlanId is not null && cupon.PlanId != plan.Id
            || cupon.MaxUsos is { } maximo && await db.Set<RedencionCupon>().CountAsync(x => x.CuponId == cupon.Id && (x.Estado == EstadoRedencionCupon.Reservada || x.Estado == EstadoRedencionCupon.Aplicada), cancellationToken) >= maximo)
        {
            return null;
        }

        var (descuento, _, _) = CalculoDescuentoCupon.Calcular(cupon, solicitud.Ciclo, precio.Value, ahora);
        if (descuento != solicitud.DescuentoEsperado)
        {
            return null;
        }

        var vence = cupon.VigenteHasta is { } fin && fin < solicitud.ReservaVenceEl ? fin : solicitud.ReservaVenceEl;
        var orden = new OrdenContratacion { CuentaId = solicitud.CuentaId, PlanId = plan.Id, CodigoPlan = plan.Codigo, NombrePlan = plan.Nombre, Ciclo = solicitud.Ciclo.ToString(), Importe = precio.Value - descuento, MaxEmpresas = plan.MaxEmpresas, MaxUsuarios = plan.MaxUsuarios, MaxComprobantesMes = plan.MaxComprobantesMes, PermiteApi = plan.PermiteApi, ClaveIdempotencia = solicitud.ClaveIdempotencia };
        var redencion = new RedencionCupon { CuentaId = solicitud.CuentaId, Cupon = cupon, Orden = orden, Estado = EstadoRedencionCupon.Reservada, ReservaVenceEl = vence, Porcentaje = cupon.Porcentaje, Descuento = descuento };
        db.Set<RedencionCupon>().Add(redencion);
        var auditoria = new Auditoria { CuentaId = solicitud.CuentaId, UsuarioId = propietario.UsuarioId, Accion = "suscripcion.cupon.reservar", Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Fecha = ahora, Detalle = JsonSerializer.Serialize(new { cupon.Codigo, precio, descuento, vence }) };
        db.Auditorias.Add(auditoria);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            db.Entry(redencion).State = EntityState.Detached;
            db.Entry(orden).State = EntityState.Detached;
            db.Entry(auditoria).State = EntityState.Detached;
            return null;
        }
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return redencion;
    }

    /// <inheritdoc />
    public Task<CuponPromocional> ObtenerDisponibleAsync(string codigo, int cuentaId, string codigoPlan, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        return db.Set<CuponPromocional>().AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == codigo && x.Activo && x.VigenteDesde <= ahoraUtc
            && (x.VigenteHasta == null || x.VigenteHasta > ahoraUtc) && (x.CuentaId == null || x.CuentaId == cuentaId)
            && (x.PlanId == null || x.Plan.Codigo == codigoPlan)
            && (x.MaxUsos == null || db.Set<RedencionCupon>().Count(r => r.CuponId == x.Id && (r.Estado == EstadoRedencionCupon.Aplicada || r.Estado == EstadoRedencionCupon.Reservada)) < x.MaxUsos), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CuponPromocional>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return await db.Set<CuponPromocional>().AsNoTracking().Include(x => x.Plan).Include(x => x.Cuenta).OrderByDescending(x => x.Id).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> CrearAsync(CuponPromocional cupon, string codigoPlan, Guid? cuentaPublica, Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message033);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AutorizadoAsync(auditoria, cancellationToken))
        {
            return false;
        }

        var codigoExiste = db.Database.IsSqlServer()
            ? await db.Set<CuponPromocional>().FromSql($"SELECT * FROM [CuponPromocional] WITH (UPDLOCK, HOLDLOCK) WHERE [Codigo] = {cupon.Codigo}").AnyAsync(cancellationToken)
            : await db.Set<CuponPromocional>().AnyAsync(x => x.Codigo == cupon.Codigo, cancellationToken);
        if (codigoExiste)
        {
            return false;
        }

        if (codigoPlan is not null)
        {
            var plan = await db.Planes.AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == codigoPlan && x.Activo, cancellationToken);
            if (plan is null || plan.PrecioMensual <= 0 || plan.PrecioAnual <= 0)
            {
                return false;
            }

            cupon.PlanId = plan.Id;
        }

        if (cuentaPublica is not null)
        {
            var cuenta = await db.Cuentas.AsNoTracking().FirstOrDefaultAsync(x => x.IdPublico == cuentaPublica && x.Activo, cancellationToken);
            if (cuenta is null)
            {
                return false;
            }

            cupon.CuentaId = cuenta.Id;
        }

        auditoria.Detalle = JsonSerializer.Serialize(new { cupon.Codigo, cupon.Porcentaje, cupon.VigenteDesde, cupon.VigenteHasta, cupon.DuracionDias, cupon.DuracionMeses, cupon.MaxUsos, codigoPlan, cuentaPublica });
        db.Set<CuponPromocional>().Add(cupon);
        db.Auditorias.Add(auditoria);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaccion is not null)
            {
                await transaccion.CommitAsync(cancellationToken);
            }

            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DesactivarAsync(Guid idPublico, Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message033);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AutorizadoAsync(auditoria, cancellationToken))
        {
            return false;
        }

        var cupon = db.Database.IsSqlServer()
            ? await db.Set<CuponPromocional>().FromSql($"SELECT * FROM [CuponPromocional] WITH (UPDLOCK, HOLDLOCK) WHERE [IdPublico] = {idPublico}").SingleOrDefaultAsync(cancellationToken)
            : await db.Set<CuponPromocional>().SingleOrDefaultAsync(x => x.IdPublico == idPublico, cancellationToken);
        if (cupon is not null)
        {
            await db.Entry(cupon).ReloadAsync(cancellationToken);
        }

        if (cupon is null)
        {
            return false;
        }

        if (cupon.Activo)
        {
            cupon.Activo = false;
            auditoria.Detalle = JsonSerializer.Serialize(new { cupon.Codigo });
            db.Auditorias.Add(auditoria);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }
    private Task<bool> AutorizadoAsync(Auditoria auditoria, CancellationToken cancellationToken)
    {
        return db.Set<PermisoPlataformaUsuario>().AnyAsync(x => x.UsuarioId == auditoria.UsuarioId && x.Usuario.Activo && x.Usuario.MfaHabilitado && x.Activo && x.Codigo == PermisosPlataforma.PagosConfigurar && (x.ExpiraEl == null || x.ExpiraEl > DateTime.UtcNow), cancellationToken);
    }
}