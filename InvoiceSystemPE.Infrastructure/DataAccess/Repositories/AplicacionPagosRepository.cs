using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Aplica pagos serializando los cambios de una misma cuenta en SQL Server.</summary>
public sealed class AplicacionPagosRepository(AppDbContext db) : IRepositorioAplicacionPagos
{
    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<PeriodoContratado> AplicarPropuestaGratuitaAsync(int cuentaId, Guid ordenId, Guid propietarioId, DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message021);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var usuario = await db.CuentasUsuarios.Where(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.IdPublico == propietarioId && x.Usuario.Activo).Select(x => x.Usuario).FirstOrDefaultAsync(cancellationToken);
        var orden = await db.Set<OrdenContratacion>().AsNoTracking().Include(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud).FirstOrDefaultAsync(x => x.IdPublico == ordenId && x.CuentaId == cuentaId, cancellationToken);
        if (cuenta is not { Activo: true } || usuario is null || orden is null || orden.PropuestaPersonalizada?.AceptadoPor != propietarioId)
        {
            return null;
        }

        var previo = await db.Set<PeriodoContratado>().FirstOrDefaultAsync(x => x.OrdenCambioSinCobroId == orden.Id && x.CuentaId == cuentaId, cancellationToken);
        if (previo is not null)
        {
            return previo;
        }

        var actual = await db.Suscripciones.Include(x => x.PeriodoContratado).Where(x => x.CuentaId == cuentaId && x.FechaInicio <= ahoraUtc).OrderByDescending(x => x.FechaInicio).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (orden.Importe != 0 || !ValidadorOrdenPersonalizada.Coincide(orden, propietarioId, ahoraUtc, true) || actual is null
            || !Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var ciclo) || !Enum.IsDefined(ciclo)
            || await db.Set<VoucherTransferencia>().AnyAsync(x => x.CuentaId == cuentaId && x.PendienteRevision, cancellationToken)
            || await db.Set<IntentoPago>().AnyAsync(x => x.Estado != EstadoIntentoPago.CerradoSinPago && x.Orden.CuentaId == cuentaId && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(pc => pc.PagoVerificadoId == p.Id)), cancellationToken))
        {
            return null;
        }

        DateTime inicio;
        if (orden.PeriodoOrigenId is null)
        {
            if (actual.Estado != EstadoSuscripcion.Prueba || await db.Suscripciones.AnyAsync(x => x.CuentaId == cuentaId && x.Estado == EstadoSuscripcion.Activa && (x.FechaFin == null || x.FechaFin > ahoraUtc), cancellationToken))
            {
                return null;
            }

            inicio = ahoraUtc;
        }
        else
        {
            var origen = actual.PeriodoContratado;
            if (actual.Estado != EstadoSuscripcion.Activa || origen is null || origen.Id != orden.PeriodoOrigenId || origen.BloqueadoPorPago
                || origen.Inicio > ahoraUtc || origen.Fin <= ahoraUtc || actual.FechaInicio != origen.Inicio || actual.FechaFin != origen.Fin
                || !ValidadorOrdenPersonalizada.CoincideConPeriodo(orden, origen)
                || orden.CambioAlFinalizar == false && (orden.InicioPropuesto is null || orden.InicioPropuesto > ahoraUtc)
                || await db.Suscripciones.AnyAsync(x => x.CuentaId == cuentaId && x.FechaInicio > origen.Inicio, cancellationToken))
            {
                return null;
            }

            if (orden.CambioAlFinalizar == false && await new SuscripcionesRepository(db).CreditoObservadoAsync(cuentaId, origen.Id, cancellationToken))
            {
                return null;
            }

            inicio = orden.CambioAlFinalizar == true ? origen.Fin : orden.InicioPropuesto.Value;
            if (orden.CambioAlFinalizar == false)
            {
                actual.FechaFin = inicio;
            }
        }

        DateTime fin;
        if (orden.CambioAlFinalizar == false)
        {
            fin = orden.FinPropuesto.Value;
        }
        else
        {
            fin = ciclo == CicloFacturacion.Mensual ? inicio.AddMonths(1) : inicio.AddYears(1);
        }
        var suscripcion = new Suscripcion { CuentaId = cuentaId, PlanId = orden.PlanId, Estado = EstadoSuscripcion.Activa, FechaInicio = inicio, FechaFin = fin };
        var periodo = new PeriodoContratado { CuentaId = cuentaId, PropuestaPersonalizadaId = orden.PropuestaPersonalizadaId, OrdenCambioSinCobroId = orden.Id, Suscripcion = suscripcion, CodigoPlan = orden.CodigoPlan, NombrePlan = orden.NombrePlan, Ciclo = ciclo, Importe = 0, ValorParaCredito = orden.CambioAlFinalizar == false ? orden.CostoPropuesto : 0, PrecioReferenciaCiclo = orden.CambioAlFinalizar == false ? orden.PrecioPeriodoPropuesto : 0, Moneda = orden.PropuestaPersonalizada.Moneda, MaxEmpresas = orden.MaxEmpresas, MaxUsuarios = orden.MaxUsuarios, MaxComprobantesMes = orden.MaxComprobantesMes, PermiteApi = orden.PermiteApi, Inicio = inicio, Fin = fin };
        db.Set<PeriodoContratado>().Add(periodo);
        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = usuario.Id, Accion = "suscripcion.plan-personalizado.aplicar-gratis", Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Fecha = ahoraUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return periodo;
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<PeriodoContratado> AplicarCuponSinCobroAsync(int cuentaId, Guid ordenId, Guid propietarioId, DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message022);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var usuario = await db.CuentasUsuarios.Where(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.IdPublico == propietarioId && x.Usuario.Activo).Select(x => x.Usuario).FirstOrDefaultAsync(cancellationToken);
        var orden = await db.Set<OrdenContratacion>().AsNoTracking().FirstOrDefaultAsync(x => x.IdPublico == ordenId && x.CuentaId == cuentaId, cancellationToken);
        if (cuenta is not { Activo: true } || usuario is null || orden is null)
        {
            return null;
        }

        var previo = await db.Set<PeriodoContratado>().FirstOrDefaultAsync(x => x.OrdenCambioSinCobroId == orden.Id && x.CuentaId == cuentaId, cancellationToken);
        if (previo is not null)
        {
            return previo;
        }

        var redencion = await db.Set<RedencionCupon>().FirstOrDefaultAsync(x => x.OrdenId == orden.Id && x.CuentaId == cuentaId, cancellationToken);
        if (redencion is null)
        {
            return null;
        }

        var cupon = db.Database.IsSqlServer()
            ? await db.Set<CuponPromocional>().FromSql($"SELECT * FROM [CuponPromocional] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {redencion.CuponId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Set<CuponPromocional>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == redencion.CuponId, cancellationToken);
        var plan = await db.Planes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == orden.PlanId && x.Activo, cancellationToken);
        var actual = await db.Suscripciones.AsNoTracking().Where(x => x.CuentaId == cuentaId).OrderByDescending(x => x.FechaInicio).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (orden.Importe != 0 || orden.PeriodoOrigenId is not null || redencion.Estado != EstadoRedencionCupon.Reservada || redencion.ReservaVenceEl is null || redencion.ReservaVenceEl <= ahoraUtc
            || cupon is not { Activo: true } || (cupon.CuentaId is not null && cupon.CuentaId != cuentaId) || (cupon.PlanId is not null && cupon.PlanId != orden.PlanId)
            || plan is null || plan.Codigo != orden.CodigoPlan || plan.MaxEmpresas != orden.MaxEmpresas || plan.MaxUsuarios != orden.MaxUsuarios
            || plan.MaxComprobantesMes != orden.MaxComprobantesMes || plan.PermiteApi != orden.PermiteApi
            || !Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var ciclo) || !Enum.IsDefined(ciclo)
            || (ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual) != redencion.Descuento
            || actual?.Estado != EstadoSuscripcion.Prueba
            || await db.Set<VoucherTransferencia>().AnyAsync(x => x.CuentaId == cuentaId && x.PendienteRevision, cancellationToken)
            || await db.Set<IntentoPago>().AnyAsync(x => x.Estado != EstadoIntentoPago.CerradoSinPago && x.Orden.CuentaId == cuentaId && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(pc => pc.PagoVerificadoId == p.Id)), cancellationToken))
        {
            return null;
        }

        var fin = ciclo == CicloFacturacion.Mensual ? ahoraUtc.AddMonths(1) : ahoraUtc.AddYears(1);
        var suscripcion = new Suscripcion { CuentaId = cuentaId, PlanId = orden.PlanId, Estado = EstadoSuscripcion.Activa, FechaInicio = ahoraUtc, FechaFin = fin };
        var periodo = new PeriodoContratado { CuentaId = cuentaId, PropuestaPersonalizadaId = orden.PropuestaPersonalizadaId, OrdenCambioSinCobroId = orden.Id, Suscripcion = suscripcion, CodigoPlan = orden.CodigoPlan, NombrePlan = orden.NombrePlan, Ciclo = ciclo, Importe = 0, ValorParaCredito = 0, PrecioReferenciaCiclo = redencion.Descuento, Moneda = "PEN", MaxEmpresas = orden.MaxEmpresas, MaxUsuarios = orden.MaxUsuarios, MaxComprobantesMes = orden.MaxComprobantesMes, PermiteApi = orden.PermiteApi, Inicio = ahoraUtc, Fin = fin };
        redencion.Estado = EstadoRedencionCupon.Aplicada;
        db.Set<PeriodoContratado>().Add(periodo);
        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = usuario.Id, Accion = "suscripcion.cupon.aplicar", Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Fecha = ahoraUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return periodo;
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<PeriodoContratado> AplicarCambioSinCobroAsync(int cuentaId, Guid ordenId, Guid propietarioId, DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message023);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var usuario = await db.CuentasUsuarios.Where(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.IdPublico == propietarioId && x.Usuario.Activo).Select(x => x.Usuario).FirstOrDefaultAsync(cancellationToken);
        var orden = await db.Set<OrdenContratacion>().AsNoTracking().FirstOrDefaultAsync(x => x.IdPublico == ordenId && x.CuentaId == cuentaId, cancellationToken);
        if (cuenta is not { Activo: true } || usuario is null || orden is null)
        {
            return null;
        }

        var previo = await db.Set<PeriodoContratado>().FirstOrDefaultAsync(x => x.OrdenCambioSinCobroId == orden.Id && x.CuentaId == cuentaId, cancellationToken);
        if (previo is not null)
        {
            return previo;
        }

        var origen = await db.Set<PeriodoContratado>().Include(x => x.Suscripcion).FirstOrDefaultAsync(x => x.Id == orden.PeriodoOrigenId && x.CuentaId == cuentaId, cancellationToken);
        var plan = await db.Planes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == orden.PlanId && x.Activo, cancellationToken);
        if (orden.CambioAlFinalizar == true)
        {
            if (orden.Importe != 0 || orden.CambioAceptadoPor != propietarioId || orden.CambioAceptadoEl is null || orden.CambioAceptadoEl > ahoraUtc
                || orden.CotizacionVenceEl is null || orden.CotizacionVenceEl <= ahoraUtc || orden.InicioPropuesto is null || orden.FinPropuesto is null
                || origen is null || origen.BloqueadoPorPago || origen.Suscripcion.Estado != EstadoSuscripcion.Activa || origen.Suscripcion.FechaInicio != origen.Inicio
                || origen.Suscripcion.FechaFin != origen.Fin || origen.Fin <= ahoraUtc || orden.InicioPropuesto != origen.Fin
                || plan is null || plan.Codigo != origen.CodigoPlan || plan.Codigo != orden.CodigoPlan || plan.Nombre != orden.NombrePlan
                || plan.MaxEmpresas != orden.MaxEmpresas || plan.MaxUsuarios != orden.MaxUsuarios || plan.MaxComprobantesMes != orden.MaxComprobantesMes || plan.PermiteApi != orden.PermiteApi
                || !Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var cicloRenovacion) || !Enum.IsDefined(cicloRenovacion) || cicloRenovacion != origen.Ciclo
                || orden.FinPropuesto != (cicloRenovacion == CicloFacturacion.Mensual ? origen.Fin.AddMonths(1) : origen.Fin.AddYears(1))
                || await db.Suscripciones.AnyAsync(x => x.CuentaId == cuentaId && x.FechaInicio > origen.Inicio, cancellationToken)
                || await db.Set<VoucherTransferencia>().AnyAsync(x => x.CuentaId == cuentaId && x.PendienteRevision, cancellationToken)
                || await db.Set<IntentoPago>().AnyAsync(x => x.Estado != EstadoIntentoPago.CerradoSinPago && x.Orden.CuentaId == cuentaId && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(pc => pc.PagoVerificadoId == p.Id)), cancellationToken))
            {
                return null;
            }

            var precio = cicloRenovacion == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual;
            var promocion = await new CuponesRepository(db).ObtenerPromocionPeriodoAsync(cuentaId, origen.Id, cancellationToken);
            if (precio <= 0 || promocion is null || orden.PrecioPeriodoPropuesto != precio || orden.CostoPropuesto != precio || orden.CreditoPropuesto != 0
                || orden.DescuentoPromocional != precio || CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, precio, promocion.InicioUtc, origen.Fin, orden.FinPropuesto.Value).Descuento != precio)
            {
                return null;
            }

            var suscripcionRenovada = new Suscripcion { CuentaId = cuentaId, PlanId = orden.PlanId, Estado = EstadoSuscripcion.Activa, FechaInicio = origen.Fin, FechaFin = orden.FinPropuesto.Value };
            var renovacion = new PeriodoContratado { CuentaId = cuentaId, PropuestaPersonalizadaId = orden.PropuestaPersonalizadaId, OrdenCambioSinCobroId = orden.Id, Suscripcion = suscripcionRenovada, CodigoPlan = orden.CodigoPlan, NombrePlan = orden.NombrePlan, Ciclo = cicloRenovacion, Importe = 0, ValorParaCredito = 0, PrecioReferenciaCiclo = precio, Moneda = "PEN", MaxEmpresas = orden.MaxEmpresas, MaxUsuarios = orden.MaxUsuarios, MaxComprobantesMes = orden.MaxComprobantesMes, PermiteApi = orden.PermiteApi, Inicio = origen.Fin, Fin = orden.FinPropuesto.Value };
            db.Set<PeriodoContratado>().Add(renovacion);
            db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = usuario.Id, Accion = "suscripcion.renovacion.sin-cobro", Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Fecha = ahoraUtc });
            await db.SaveChangesAsync(cancellationToken);
            if (transaccion is not null)
            {
                await transaccion.CommitAsync(cancellationToken);
            }

            return renovacion;
        }

        if (orden.Importe != 0 || orden.CambioAlFinalizar != false || orden.CambioAceptadoPor != propietarioId || orden.CambioAceptadoEl is null
            || orden.CotizacionVenceEl is null || orden.CotizacionVenceEl <= ahoraUtc || orden.InicioPropuesto is null || orden.FinPropuesto is null
            || origen is null || origen.BloqueadoPorPago || origen.Suscripcion.Estado != EstadoSuscripcion.Activa
            || origen.Suscripcion.FechaInicio != origen.Inicio || origen.Suscripcion.FechaFin != origen.Fin
            || orden.InicioPropuesto < origen.Inicio || orden.InicioPropuesto > ahoraUtc || orden.FinPropuesto != origen.Fin || origen.Fin <= ahoraUtc
            || plan is null || plan.Codigo != orden.CodigoPlan || plan.Nombre != orden.NombrePlan || plan.MaxEmpresas != orden.MaxEmpresas
            || plan.MaxUsuarios != orden.MaxUsuarios || plan.MaxComprobantesMes != orden.MaxComprobantesMes || plan.PermiteApi != orden.PermiteApi
            || !Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var ciclo) || !Enum.IsDefined(ciclo) || ciclo != origen.Ciclo
            || (ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual) != orden.PrecioPeriodoPropuesto
            || await db.Suscripciones.AnyAsync(x => x.CuentaId == cuentaId && x.FechaInicio > origen.Inicio, cancellationToken)
            || await db.Set<VoucherTransferencia>().AnyAsync(x => x.CuentaId == cuentaId && x.PendienteRevision, cancellationToken)
            || await db.Set<IntentoPago>().AnyAsync(x => x.Estado != EstadoIntentoPago.CerradoSinPago && x.Orden.CuentaId == cuentaId && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(pc => pc.PagoVerificadoId == p.Id)), cancellationToken))
        {
            return null;
        }

        if (await new SuscripcionesRepository(db).CreditoObservadoAsync(cuentaId, origen.Id, cancellationToken))
        {
            return null;
        }

        var proporcion = (decimal)(origen.Fin - orden.InicioPropuesto.Value).Ticks / (origen.Fin - origen.Inicio).Ticks;
        var credito = decimal.Round((origen.ValorParaCredito ?? origen.Importe) * proporcion, 2, MidpointRounding.AwayFromZero);
        var costo = decimal.Round(orden.PrecioPeriodoPropuesto.Value * proporcion, 2, MidpointRounding.AwayFromZero);
        if (credito > costo || orden.CreditoPropuesto != credito || orden.CostoPropuesto != costo || costo - credito != 0)
        {
            return null;
        }

        var inicio = orden.InicioPropuesto.Value;
        origen.Suscripcion.FechaFin = inicio;
        var suscripcion = new Suscripcion { CuentaId = cuentaId, PlanId = orden.PlanId, Estado = EstadoSuscripcion.Activa, FechaInicio = inicio, FechaFin = origen.Fin };
        var periodo = new PeriodoContratado { CuentaId = cuentaId, PropuestaPersonalizadaId = orden.PropuestaPersonalizadaId, OrdenCambioSinCobroId = orden.Id, Suscripcion = suscripcion, CodigoPlan = orden.CodigoPlan, NombrePlan = orden.NombrePlan, Ciclo = ciclo, Importe = 0, ValorParaCredito = costo, PrecioReferenciaCiclo = orden.PrecioPeriodoPropuesto, Moneda = "PEN", MaxEmpresas = orden.MaxEmpresas, MaxUsuarios = orden.MaxUsuarios, MaxComprobantesMes = orden.MaxComprobantesMes, PermiteApi = orden.PermiteApi, Inicio = inicio, Fin = origen.Fin };
        db.Set<PeriodoContratado>().Add(periodo);
        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = usuario.Id, Accion = "suscripcion.cambio.sin-cobro", Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Fecha = ahoraUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return periodo;
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<PeriodoContratado> AplicarCambioAsync(int cuentaId, long pagoId, DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message024);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        if (cuenta is not { Activo: true })
        {
            return null;
        }

        var previo = await db.Set<PeriodoContratado>().FirstOrDefaultAsync(x => x.PagoVerificadoId == pagoId && x.CuentaId == cuentaId, cancellationToken);
        if (previo is not null)
        {
            return previo;
        }

        var pago = await db.Set<PagoVerificado>().AsNoTracking().Include(x => x.IntentoPago).ThenInclude(x => x.Orden).ThenInclude(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud)
            .FirstOrDefaultAsync(x => x.Id == pagoId && x.IntentoPago.Orden.CuentaId == cuentaId, cancellationToken);
        var orden = pago?.IntentoPago?.Orden;
        if (orden?.PropuestaPersonalizadaId is not null && (pago.IntentoPago.AceptadoPor is null || pago.IntentoPago.AceptadoEl is null || !ValidadorOrdenPersonalizada.Coincide(orden, pago.IntentoPago.AceptadoPor.Value, pago.IntentoPago.AceptadoEl.Value))
            || orden?.PeriodoOrigenId is null || orden.CambioAlFinalizar is null || orden.CambioAceptadoPor is null || orden.CambioAceptadoEl is null
            || orden.CotizacionVenceEl is null || orden.CambioAceptadoEl >= orden.CotizacionVenceEl || pago.IntentoPago.AceptadoEl is null
            || pago.IntentoPago.AceptadoEl >= orden.CotizacionVenceEl || pago.IntentoPago.AceptadoEl < orden.CambioAceptadoEl || pago.IntentoPago.AceptadoPor != orden.CambioAceptadoPor
            || pago.RevisionRequerida || pago.DisputaDetectada || pago.ReversionDetectada || pago.CentimosDevueltos != 0
            || pago.Importe != orden.Importe || pago.Importe <= 0 || pago.Moneda != "PEN" || orden.InicioPropuesto is null || orden.FinPropuesto is null
            || orden.InicioPropuesto >= orden.FinPropuesto || !Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var ciclo) || !Enum.IsDefined(ciclo))
        {
            return null;
        }

        var origen = await db.Set<PeriodoContratado>().Include(x => x.Suscripcion).Include(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud)
            .FirstOrDefaultAsync(x => x.Id == orden.PeriodoOrigenId && x.CuentaId == cuentaId, cancellationToken);
        if (origen is null || origen.BloqueadoPorPago || origen.Suscripcion.Estado != EstadoSuscripcion.Activa
            || orden.PropuestaPersonalizadaId is not null && !ValidadorOrdenPersonalizada.CoincideConPeriodo(orden, origen)
            || origen.Suscripcion.FechaInicio != origen.Inicio || origen.Suscripcion.FechaFin != origen.Fin
            || await db.Suscripciones.AnyAsync(x => x.CuentaId == cuentaId && x.FechaInicio > origen.Inicio, cancellationToken))
        {
            return null;
        }

        if (orden.CambioAlFinalizar == false && await new SuscripcionesRepository(db).CreditoObservadoAsync(cuentaId, origen.Id, cancellationToken))
        {
            return null;
        }

        var propuestaPeriodoId = orden.PropuestaPersonalizadaId;
        if (pago.IntentoPago.Medio == MedioIntentoPago.CargoRecurrente && origen.PropuestaPersonalizadaId is not null)
        {
            var reservaPersonalizada = await db.Set<ReservaRenovacion>().AsNoTracking().Include(x => x.AutorizacionRenovacion)
                .FirstOrDefaultAsync(x => x.IntentoPagoId == pago.IntentoPago.Id && x.PeriodoOrigenId == origen.Id && x.CuentaId == cuentaId, cancellationToken);
            var autorizacion = reservaPersonalizada?.AutorizacionRenovacion;
            var precio = autorizacion is null ? null : CondicionesRenovacionPersonalizada.Precio(origen, autorizacion.AceptadoPor);
            if (autorizacion is null || autorizacion.CuentaId != cuentaId || autorizacion.PeriodoContratadoId != origen.Id || autorizacion.AceptadoPor != pago.IntentoPago.AceptadoPor
                || precio is null || precio != reservaPersonalizada.PrecioPeriodo || reservaPersonalizada.Importe != pago.Importe || precio - reservaPersonalizada.Descuento != pago.Importe
                || pago.Importe > autorizacion.ImporteMaximo || autorizacion.CodigoPlan != origen.CodigoPlan || autorizacion.Ciclo != origen.Ciclo || autorizacion.Moneda != origen.Moneda
                || reservaPersonalizada.Descuento != orden.DescuentoPromocional || orden.PrecioPeriodoPropuesto != precio || orden.CostoPropuesto != precio
                || reservaPersonalizada.InicioPropuesto != orden.InicioPropuesto || reservaPersonalizada.FinPropuesto != orden.FinPropuesto
                || orden.CambioAlFinalizar != true || orden.PlanId != origen.Suscripcion.PlanId || orden.CodigoPlan != origen.CodigoPlan || orden.NombrePlan != origen.NombrePlan
                || ciclo != origen.Ciclo || pago.Moneda != origen.Moneda || orden.MaxEmpresas != origen.MaxEmpresas || orden.MaxUsuarios != origen.MaxUsuarios
                || orden.MaxComprobantesMes != origen.MaxComprobantesMes || orden.PermiteApi != origen.PermiteApi)
            {
                return null;
            }

            propuestaPeriodoId = origen.PropuestaPersonalizadaId;
        }

        var inicio = orden.InicioPropuesto.Value;
        var fin = orden.FinPropuesto.Value;
        if (orden.CambioAlFinalizar == true ? inicio != origen.Fin || ahoraUtc > inicio : inicio < origen.Inicio || inicio > ahoraUtc || inicio >= origen.Fin || fin != origen.Fin || ahoraUtc >= fin)
        {
            return null;
        }

        if (orden.CambioAlFinalizar == false)
        {
            origen.Suscripcion.FechaFin = inicio;
        }

        var suscripcion = new Suscripcion { CuentaId = cuentaId, PlanId = orden.PlanId, Estado = EstadoSuscripcion.Activa, FechaInicio = inicio, FechaFin = fin };
        var periodo = new PeriodoContratado { CuentaId = cuentaId, PropuestaPersonalizadaId = propuestaPeriodoId, PagoVerificadoId = pagoId, Suscripcion = suscripcion, CodigoPlan = orden.CodigoPlan, NombrePlan = orden.NombrePlan, Ciclo = ciclo, Importe = pago.Importe, ValorParaCredito = orden.CambioAlFinalizar == true ? pago.Importe : orden.CostoPropuesto, PrecioReferenciaCiclo = orden.PrecioPeriodoPropuesto, Moneda = pago.Moneda, MaxEmpresas = orden.MaxEmpresas, MaxUsuarios = orden.MaxUsuarios, MaxComprobantesMes = orden.MaxComprobantesMes, PermiteApi = orden.PermiteApi, Inicio = inicio, Fin = fin };
        db.Set<PeriodoContratado>().Add(periodo);
        db.Auditorias.Add(AuditoriaPeriodoPagado(cuentaId, orden, pago, ahoraUtc, "cambio"));
        await db.SaveChangesAsync(cancellationToken);
        if (pago.IntentoPago.Medio == MedioIntentoPago.CargoRecurrente && orden.CambioAlFinalizar == true && origen.CodigoPlan == orden.CodigoPlan && origen.Ciclo == ciclo)
        {
            var reserva = await db.Set<ReservaRenovacion>().AsNoTracking().FirstOrDefaultAsync(x => x.IntentoPagoId == pago.IntentoPago.Id && x.PeriodoOrigenId == origen.Id && x.CuentaId == cuentaId, cancellationToken);
            if (reserva is not null)
            {
                var vigente = db.Set<AutorizacionRenovacion>().Where(x => x.Id == reserva.AutorizacionRenovacionId && x.CuentaId == cuentaId && x.PeriodoContratadoId == origen.Id && x.RevocadaEl == null);
                if (db.Database.IsRelational())
                {
                    await vigente.ExecuteUpdateAsync(x => x.SetProperty(a => a.PeriodoContratadoId, periodo.Id), cancellationToken);
                }
                else
                {
                    var seguimiento = await vigente.SingleOrDefaultAsync(cancellationToken);
                    if (seguimiento is not null)
                    {
                        seguimiento.PeriodoContratadoId = periodo.Id;
                        await db.SaveChangesAsync(cancellationToken);
                    }
                }
            }
        }

        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return periodo;
    }

    /// <inheritdoc />
    public async Task<bool> RegistrarRevisionAsync(Guid pagoId, int operadorId, string motivo, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message025);
        }

        var cuentaId = await db.Set<PagoVerificado>().AsNoTracking().Where(p => p.IdPublico == pagoId).Select(p => (int?)p.IntentoPago.Orden.CuentaId).FirstOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return false;
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var pago = await db.Set<PagoVerificado>().FirstOrDefaultAsync(p => p.IdPublico == pagoId && p.IntentoPago.Orden.CuentaId == cuentaId, cancellationToken);
        if (pago is not null)
        {
            await db.Entry(pago).ReloadAsync(cancellationToken);
        }

        if (cuenta is null || pago is not { RevisionRequerida: true })
        {
            return false;
        }

        pago.RevisionRequerida = false;
        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = operadorId, Accion = "plataforma.pagos.incidencia.revisar", Entidad = nameof(PagoVerificado), EntidadId = pago.IdPublico.ToString(), Fecha = ahoraUtc, Detalle = System.Text.Json.JsonSerializer.Serialize(new { motivo, pago.CentimosDevueltos, pago.DisputaDetectada, pago.ReversionDetectada }) });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <inheritdoc />
    public async Task<int> RehabilitarPeriodosAsync(Guid cuentaId, int operadorId, string motivo, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message025);
        }

        var id = await db.Cuentas.AsNoTracking().Where(c => c.IdPublico == cuentaId).Select(c => (int?)c.Id).FirstOrDefaultAsync(cancellationToken);
        if (id is null)
        {
            return 0;
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (cuenta is not { Activo: true } || await db.Set<PagoVerificado>().AnyAsync(p => p.RevisionRequerida && p.IntentoPago.Orden.CuentaId == id, cancellationToken))
        {
            return 0;
        }

        // Solo los períodos que aún no terminan; los pasados quedan como historial del bloqueo.
        var periodos = await db.Set<PeriodoContratado>().Where(p => p.CuentaId == id && p.BloqueadoPorPago && p.Fin > ahoraUtc).ToListAsync(cancellationToken);
        if (periodos.Count == 0)
        {
            return 0;
        }

        foreach (var periodo in periodos)
        {
            periodo.BloqueadoPorPago = false;
        }

        db.Auditorias.Add(new Auditoria { CuentaId = id, UsuarioId = operadorId, Accion = "plataforma.periodos.rehabilitar", Entidad = nameof(PeriodoContratado), EntidadId = cuentaId.ToString(), Fecha = ahoraUtc, Detalle = System.Text.Json.JsonSerializer.Serialize(new { motivo, periodos = periodos.Count }) });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return periodos.Count;
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<bool> RegistrarIncidenciaAsync(CargoPasarela cargo, DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (cargo is null || cargo.OrdenId == Guid.Empty || string.IsNullOrWhiteSpace(cargo.Id) || cargo.Moneda != "PEN" || cargo.Centimos <= 0
            || cargo.CentimosDevueltos < 0 || cargo.CentimosDevueltos > cargo.Centimos || cargo.CentimosActuales < 0 || cargo.CentimosActuales > cargo.Centimos
            || cargo.CentimosActuales != cargo.Centimos - cargo.CentimosDevueltos)
        {
            return false;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message025);
        }

        var cuentaId = await db.Set<IntentoPago>().AsNoTracking().Where(x => (x.Medio == MedioIntentoPago.CargoTokenizado || x.Medio == MedioIntentoPago.CargoRecurrente) && x.ReferenciaProveedor == cargo.Id && x.Orden.IdPublico == cargo.OrdenId).Select(x => (int?)x.Orden.CuentaId).FirstOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return false;
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var pago = await db.Set<PagoVerificado>().Include(x => x.IntentoPago).ThenInclude(x => x.Orden)
            .FirstOrDefaultAsync(x => x.ReferenciaProveedor == cargo.Id && x.IntentoPago.Orden.IdPublico == cargo.OrdenId && x.IntentoPago.Orden.CuentaId == cuentaId, cancellationToken);
        if (pago is not null)
        {
            await db.Entry(pago).ReloadAsync(cancellationToken);
        }
        if (cuenta is null || pago is null || cargo.Centimos != checked((long)(pago.Importe * 100)))
        {
            return false;
        }

        var devuelto = Math.Max(pago.CentimosDevueltos, cargo.CentimosDevueltos);
        var disputa = pago.DisputaDetectada || cargo.EnDisputa;
        var reversion = pago.ReversionDetectada || !cargo.Capturado || !cargo.Pagado;
        var incidencia = devuelto > 0 || disputa || reversion;
        var cambio = devuelto != pago.CentimosDevueltos || disputa != pago.DisputaDetectada || reversion != pago.ReversionDetectada;
        if (cambio)
        {
            pago.CentimosDevueltos = devuelto;
            pago.DisputaDetectada = disputa;
            pago.ReversionDetectada = reversion;
            pago.RevisionRequerida = incidencia;
            var periodo = await db.Set<PeriodoContratado>().FirstOrDefaultAsync(x => x.PagoVerificadoId == pago.Id && x.CuentaId == cuentaId, cancellationToken);
            if (periodo is not null && (disputa || reversion || devuelto >= cargo.Centimos))
            {
                periodo.BloqueadoPorPago = true;
                await BloquearPeriodosFinanciadosAsync(cuentaId.Value, periodo.Id, cancellationToken);
            }

            db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, Accion = "plataforma.pagos.incidencia", Entidad = nameof(PagoVerificado), EntidadId = pago.IdPublico.ToString(), Fecha = ahoraUtc, Detalle = System.Text.Json.JsonSerializer.Serialize(new { centimosDevueltos = devuelto, disputa, reversion }) });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <summary>Extiende la suspensión a mejoras inmediatas que utilizaron crédito del período afectado.</summary>
    private async Task BloquearPeriodosFinanciadosAsync(int cuentaId, long periodoOrigenId, CancellationToken cancellationToken)
    {
        var visitados = new HashSet<long> { periodoOrigenId };
        var pendientes = new Queue<long>();
        pendientes.Enqueue(periodoOrigenId);
        while (pendientes.TryDequeue(out var origenId))
        {
            var dependientes = await db.Set<PeriodoContratado>().Where(p => p.CuentaId == cuentaId &&
                (p.PagoVerificado != null && p.PagoVerificado.IntentoPago.Orden.PeriodoOrigenId == origenId && p.PagoVerificado.IntentoPago.Orden.CambioAlFinalizar == false && p.PagoVerificado.IntentoPago.Orden.CreditoPropuesto > 0
                || p.VoucherTransferencia != null && p.VoucherTransferencia.Orden.PeriodoOrigenId == origenId && p.VoucherTransferencia.Orden.CambioAlFinalizar == false && p.VoucherTransferencia.Orden.CreditoPropuesto > 0
                || p.OrdenCambioSinCobro != null && p.OrdenCambioSinCobro.PeriodoOrigenId == origenId && p.OrdenCambioSinCobro.CambioAlFinalizar == false && p.OrdenCambioSinCobro.CreditoPropuesto > 0)).ToListAsync(cancellationToken);
            foreach (var dependiente in dependientes.Where(dependiente => visitados.Add(dependiente.Id)))
            {
                dependiente.BloqueadoPorPago = true;
                pendientes.Enqueue(dependiente.Id);
            }
        }
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<PeriodoContratado> AplicarDesdePruebaAsync(int cuentaId, long pagoId, DateTime inicioUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message024);
        }

        // La reserva de la cuenta serializa pagos distintos y reintentos antes de revisar la suscripción vigente.
        await using var transaccion = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        if (cuenta is null || !cuenta.Activo)
        {
            return null;
        }

        var pago = await db.Set<PagoVerificado>().AsNoTracking()
            .Include(x => x.IntentoPago).ThenInclude(x => x.Orden).ThenInclude(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud)
            .FirstOrDefaultAsync(x => x.Id == pagoId && x.IntentoPago.Orden.CuentaId == cuentaId, cancellationToken);
        if (pago is null)
        {
            return null;
        }

        var previo = await db.Set<PeriodoContratado>().FirstOrDefaultAsync(x => x.PagoVerificadoId == pagoId && x.CuentaId == cuentaId, cancellationToken);
        if (previo is not null)
        {
            return previo;
        }

        var orden = pago.IntentoPago.Orden;
        var redencion = await db.Set<RedencionCupon>().FirstOrDefaultAsync(x => x.OrdenId == orden.Id, cancellationToken);
        if (redencion is not null)
        {
            await db.Entry(redencion).ReloadAsync(cancellationToken);
        }

        if (orden.PropuestaPersonalizadaId is not null && (pago.IntentoPago.Medio is not (MedioIntentoPago.Orden or MedioIntentoPago.CargoTokenizado or MedioIntentoPago.Izipay) || pago.IntentoPago.AceptadoPor is null || pago.IntentoPago.AceptadoEl is null || !ValidadorOrdenPersonalizada.Coincide(orden, pago.IntentoPago.AceptadoPor.Value, pago.IntentoPago.AceptadoEl.Value) || redencion is not null)
            || orden.PeriodoOrigenId is not null || pago.RevisionRequerida || pago.DisputaDetectada || pago.ReversionDetectada || pago.CentimosDevueltos != 0 || pago.IntentoPago.AceptadoPor is null || pago.IntentoPago.AceptadoEl is null || pago.Importe != orden.Importe || pago.Moneda != "PEN" || !Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var ciclo) || !Enum.IsDefined(ciclo)
            || redencion is not null && (redencion.CuentaId != cuentaId || redencion.Estado != EstadoRedencionCupon.Reservada || redencion.ReservaVenceEl is null || pago.IntentoPago.AceptadoEl >= redencion.ReservaVenceEl))
        {
            return null;
        }

        var actual = await db.Suscripciones.Where(x => x.CuentaId == cuentaId && x.FechaInicio <= inicioUtc).OrderByDescending(x => x.FechaInicio).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (actual is null || actual.Estado != EstadoSuscripcion.Prueba || await db.Suscripciones.AnyAsync(x => x.CuentaId == cuentaId && x.Estado == EstadoSuscripcion.Activa && (x.FechaFin == null || x.FechaFin > inicioUtc), cancellationToken))
        {
            return null;
        }

        var fin = ciclo == CicloFacturacion.Mensual ? inicioUtc.AddMonths(1) : inicioUtc.AddYears(1);
        var suscripcion = new Suscripcion { CuentaId = cuentaId, PlanId = orden.PlanId, Estado = EstadoSuscripcion.Activa, FechaInicio = inicioUtc, FechaFin = fin };
        var periodo = new PeriodoContratado { CuentaId = cuentaId, PropuestaPersonalizadaId = orden.PropuestaPersonalizadaId, PagoVerificadoId = pagoId, Suscripcion = suscripcion, CodigoPlan = orden.CodigoPlan, NombrePlan = orden.NombrePlan, Ciclo = ciclo, Importe = pago.Importe, ValorParaCredito = pago.Importe, PrecioReferenciaCiclo = orden.Importe + (redencion?.Descuento ?? 0), Moneda = pago.Moneda, MaxEmpresas = orden.MaxEmpresas, MaxUsuarios = orden.MaxUsuarios, MaxComprobantesMes = orden.MaxComprobantesMes, PermiteApi = orden.PermiteApi, Inicio = inicioUtc, Fin = fin };
        db.Set<PeriodoContratado>().Add(periodo);
        db.Auditorias.Add(AuditoriaPeriodoPagado(cuentaId, orden, pago, inicioUtc, "inicial"));
        if (redencion is not null)
        {
            redencion.Estado = EstadoRedencionCupon.Aplicada;
            db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, Accion = "suscripcion.cupon.aplicar", Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Fecha = inicioUtc });
        }
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return periodo;
    }

    /// <summary>
    /// Auditoría de un período activado por un pago verificado, sin referencias del proveedor ni datos de tarjeta.
    /// </summary>
    /// <param name="cuentaId">Cuenta.</param>
    /// <param name="orden">Orden pagada.</param>
    /// <param name="pago">Pago verificado.</param>
    /// <param name="fechaUtc">Fecha de aplicación.</param>
    /// <param name="tipo">inicial o cambio.</param>
    /// <returns>El registro de auditoría.</returns>
    private static Auditoria AuditoriaPeriodoPagado(int cuentaId, OrdenContratacion orden, PagoVerificado pago, DateTime fechaUtc, string tipo)
    {
        return new Auditoria
        {
            CuentaId = cuentaId,
            Accion = AccionesAuditoria.PeriodoPagadoAplicado,
            Entidad = nameof(OrdenContratacion),
            EntidadId = orden.IdPublico.ToString(),
            Fecha = fechaUtc,
            Detalle = System.Text.Json.JsonSerializer.Serialize(new { Tipo = tipo, orden.CodigoPlan, orden.Ciclo, pago.Importe, pago.Moneda, Pago = pago.IdPublico })
        };
    }
}