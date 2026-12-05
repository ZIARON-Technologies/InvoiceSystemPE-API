using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Reserva la renovación con las condiciones vigentes y bloqueo por cuenta.</summary>
public sealed class ReservasRenovacionRepository(AppDbContext db, OpcionesTarjetasPago opciones) : IRepositorioReservasRenovacion
{
    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<PeriodoContratado> AplicarGratuitaAsync(Guid reservaId, string versionCondiciones, DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (reservaId == Guid.Empty || (!opciones.RenovacionPublicada() || opciones.VersionCondicionesRenovacion != versionCondiciones))
        {
            return null;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("La renovación gratuita requiere SQL Server.");
        }

        var cuentaId = await db.Set<ReservaRenovacion>().AsNoTracking().Where(x => x.IdPublico == reservaId).Select(x => (int?)x.CuentaId).FirstOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return null;
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId.Value}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.AsNoTracking().SingleOrDefaultAsync(x => x.Id == cuentaId.Value, cancellationToken);
        var reserva = await db.Set<ReservaRenovacion>().AsNoTracking().Include(x => x.AutorizacionRenovacion).ThenInclude(x => x.TarjetaPago)
            .Include(x => x.PeriodoOrigen).ThenInclude(x => x.Suscripcion)
            .Include(x => x.PeriodoOrigen).ThenInclude(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud).SingleOrDefaultAsync(x => x.IdPublico == reservaId && x.CuentaId == cuentaId.Value, cancellationToken);
        if (cuenta is not { Activo: true } || reserva is null)
        {
            return null;
        }

        var ordenAnterior = await db.Set<OrdenContratacion>().AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == cuenta.Id && x.ClaveIdempotencia == reserva.IdPublico, cancellationToken);
        if (ordenAnterior is not null)
        {
            return await db.Set<PeriodoContratado>().AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == cuenta.Id && x.OrdenCambioSinCobroId == ordenAnterior.Id && ordenAnterior.PeriodoOrigenId == reserva.PeriodoOrigenId, cancellationToken);
        }

        var autorizacion = reserva.AutorizacionRenovacion;
        var origen = reserva.PeriodoOrigen;
        if (reserva.IntentoPagoId is not null || reserva.Importe != 0 || autorizacion is null || autorizacion.RevocadaEl is not null || autorizacion.AceptadoEl > ahoraUtc || autorizacion.VersionCondiciones != versionCondiciones || autorizacion.HuellaCondiciones != opciones.HuellaCondicionesRenovacion()
            || autorizacion.CuentaId != cuenta.Id || autorizacion.PeriodoContratadoId != reserva.PeriodoOrigenId || autorizacion.TarjetaPago is not { Estado: EstadoTarjetaPago.Activa, TarjetaProtegida: not null } || autorizacion.TarjetaPago.CuentaId != cuenta.Id
            || origen is null || origen.CuentaId != cuenta.Id || origen.BloqueadoPorPago || origen.Suscripcion.Estado != EstadoSuscripcion.Activa || origen.Suscripcion.FechaInicio != origen.Inicio || origen.Suscripcion.FechaFin != origen.Fin
            || origen.Inicio > ahoraUtc || origen.Fin <= ahoraUtc || origen.Fin != reserva.InicioPropuesto || origen.CodigoPlan != autorizacion.CodigoPlan || origen.Ciclo != autorizacion.Ciclo || origen.Moneda != autorizacion.Moneda || autorizacion.Moneda != "PEN")
        {
            return null;
        }

        var titular = await db.CuentasUsuarios.AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == cuenta.Id && x.EsPropietario && x.Usuario.Activo && x.Usuario.IdPublico == autorizacion.AceptadoPor, cancellationToken);
        var posterior = await db.Set<PeriodoContratado>().AnyAsync(x => x.CuentaId == cuenta.Id && x.Id != origen.Id && x.Fin > ahoraUtc && x.Inicio >= origen.Fin, cancellationToken);
        var pendiente = await db.Set<IntentoPago>().AnyAsync(x => x.Estado != EstadoIntentoPago.CerradoSinPago && x.Orden.CuentaId == cuenta.Id && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(t => t.PagoVerificadoId == p.Id)), cancellationToken);
        var voucher = await db.Set<VoucherTransferencia>().AnyAsync(x => x.CuentaId == cuenta.Id && x.PendienteRevision, cancellationToken);
        if (titular is null || posterior || pendiente || voucher || !Enum.IsDefined(origen.Ciclo))
        {
            return null;
        }

        var planId = origen.Suscripcion.PlanId;
        var plan = db.Database.IsSqlServer()
            ? await db.Planes.FromSqlInterpolated($"SELECT * FROM [Plan] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {planId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Planes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
        if (plan is null || !plan.Activo || plan.Codigo != autorizacion.CodigoPlan
            || origen.PropuestaPersonalizadaId is null && (plan.MaxEmpresas != origen.MaxEmpresas || plan.MaxUsuarios != origen.MaxUsuarios || plan.MaxComprobantesMes != origen.MaxComprobantesMes || plan.PermiteApi != origen.PermiteApi))
        {
            return null;
        }

        var precioNegociado = origen.PropuestaPersonalizadaId is null ? (decimal?)null : CondicionesRenovacionPersonalizada.Precio(origen, autorizacion.AceptadoPor);
        if (origen.PropuestaPersonalizadaId is not null && precioNegociado is null)
        {
            return null;
        }

        var precio = precioNegociado ?? (origen.Ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual);
        var fin = origen.Ciclo == CicloFacturacion.Mensual ? origen.Fin.AddMonths(1) : origen.Fin.AddYears(1);
        var promocion = await new CuponesRepository(db).ObtenerPromocionPeriodoAsync(cuenta.Id, origen.Id, cancellationToken);
        if (precio <= 0 || promocion is null || precio != reserva.PrecioPeriodo || reserva.Descuento != precio || reserva.FinPropuesto != fin
            || CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, precio, promocion.InicioUtc, origen.Fin, fin).Descuento != precio)
        {
            return null;
        }

        var orden = new OrdenContratacion { CuentaId = cuenta.Id, PlanId = plan.Id, CodigoPlan = plan.Codigo, NombrePlan = origen.NombrePlan, Ciclo = origen.Ciclo.ToString(), Importe = 0, ClaveIdempotencia = reserva.IdPublico, PeriodoOrigenId = origen.Id, CambioAlFinalizar = true, InicioPropuesto = reserva.InicioPropuesto, FinPropuesto = fin, CreditoPropuesto = 0, CostoPropuesto = precio, PrecioPeriodoPropuesto = precio, DescuentoPromocional = precio, CotizacionVenceEl = origen.Fin, CambioAceptadoPor = autorizacion.AceptadoPor, CambioAceptadoEl = autorizacion.AceptadoEl, MaxEmpresas = origen.MaxEmpresas, MaxUsuarios = origen.MaxUsuarios, MaxComprobantesMes = origen.MaxComprobantesMes, PermiteApi = origen.PermiteApi };
        var suscripcion = new Suscripcion { CuentaId = cuenta.Id, PlanId = plan.Id, Estado = EstadoSuscripcion.Activa, FechaInicio = origen.Fin, FechaFin = fin };
        var periodo = new PeriodoContratado { CuentaId = cuenta.Id, PropuestaPersonalizadaId = origen.PropuestaPersonalizadaId, OrdenCambioSinCobro = orden, Suscripcion = suscripcion, CodigoPlan = plan.Codigo, NombrePlan = origen.NombrePlan, Ciclo = origen.Ciclo, Importe = 0, ValorParaCredito = 0, PrecioReferenciaCiclo = precio, Moneda = autorizacion.Moneda, MaxEmpresas = origen.MaxEmpresas, MaxUsuarios = origen.MaxUsuarios, MaxComprobantesMes = origen.MaxComprobantesMes, PermiteApi = origen.PermiteApi, Inicio = origen.Fin, Fin = fin };
        db.Set<PeriodoContratado>().Add(periodo);
        db.Auditorias.Add(new Auditoria { CuentaId = cuenta.Id, UsuarioId = titular.UsuarioId, Accion = "suscripcion.renovacion.gratuita", Entidad = nameof(ReservaRenovacion), EntidadId = reserva.IdPublico.ToString(), Fecha = ahoraUtc });
        await db.SaveChangesAsync(cancellationToken);
        var autorizacionVigente = db.Set<AutorizacionRenovacion>().Where(x => x.Id == autorizacion.Id && x.CuentaId == cuenta.Id && x.PeriodoContratadoId == origen.Id && x.RevocadaEl == null);
        if (db.Database.IsRelational())
        {
            await autorizacionVigente.ExecuteUpdateAsync(x => x.SetProperty(a => a.PeriodoContratadoId, periodo.Id), cancellationToken);
        }
        else
        {
            var seguimiento = await autorizacionVigente.SingleOrDefaultAsync(cancellationToken);
            if (seguimiento is not null)
            {
                seguimiento.PeriodoContratadoId = periodo.Id;
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return periodo;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CandidatoRenovacion>> ListarCandidatosAsync(long despuesDe, int tamano, string versionCondiciones, DateTime ahoraUtc, TimeSpan anticipacion, CancellationToken cancellationToken = default)
    {
        if (despuesDe < 0 || tamano is < 1 or > 100 || (!opciones.RenovacionPublicada() || opciones.VersionCondicionesRenovacion != versionCondiciones) || anticipacion <= TimeSpan.Zero || anticipacion > TimeSpan.FromDays(31))
        {
            return [];
        }

        var huella = opciones.HuellaCondicionesRenovacion();
        var limite = ahoraUtc.Add(anticipacion);
        return await db.Set<AutorizacionRenovacion>().AsNoTracking()
            .Where(x => x.Id > despuesDe && x.RevocadaEl == null && x.VersionCondiciones == versionCondiciones && x.HuellaCondiciones == huella && x.Cuenta.Activo
                && x.TarjetaPago.Estado == EstadoTarjetaPago.Activa && x.PeriodoContratado.Inicio <= ahoraUtc && x.PeriodoContratado.Fin > ahoraUtc && x.PeriodoContratado.Fin <= limite
                && (!db.Set<ReservaRenovacion>().Any(r => r.PeriodoOrigenId == x.PeriodoContratadoId)
                    || db.Set<ReservaRenovacion>().Any(r => r.PeriodoOrigenId == x.PeriodoContratadoId && r.AutorizacionRenovacionId == x.Id && (r.IntentoPagoId == null || r.IntentoPago.Estado == EstadoIntentoPago.Reservado))))
            .OrderBy(x => x.Id).Take(tamano).Select(x => new CandidatoRenovacion(x.Id, x.IdPublico)).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<EnvioRenovacionReservado> TomarParaEnvioAsync(Guid reservaId, string versionCondiciones, DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (reservaId == Guid.Empty || (!opciones.RenovacionPublicada() || opciones.VersionCondicionesRenovacion != versionCondiciones))
        {
            return null;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("La preparación de envío requiere SQL Server.");
        }

        var cuentaId = await db.Set<ReservaRenovacion>().AsNoTracking().Where(x => x.IdPublico == reservaId).Select(x => (int?)x.CuentaId).FirstOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return null;
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId.Value}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.AsNoTracking().SingleOrDefaultAsync(x => x.Id == cuentaId.Value, cancellationToken);
        var reserva = await db.Set<ReservaRenovacion>().AsNoTracking().Include(x => x.IntentoPago).ThenInclude(x => x.Orden)
            .Include(x => x.AutorizacionRenovacion).ThenInclude(x => x.TarjetaPago)
            .Include(x => x.PeriodoOrigen).ThenInclude(x => x.Suscripcion)
            .Include(x => x.PeriodoOrigen).ThenInclude(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud).SingleOrDefaultAsync(x => x.IdPublico == reservaId && x.CuentaId == cuentaId.Value, cancellationToken);
        var autorizacion = reserva?.AutorizacionRenovacion;
        var periodo = reserva?.PeriodoOrigen;
        var intento = reserva?.IntentoPago;
        if (cuenta is not { Activo: true } || reserva is null || intento is not { Medio: MedioIntentoPago.CargoRecurrente, Estado: EstadoIntentoPago.Reservado, ReferenciaProveedor: null }
            || autorizacion is null || autorizacion.RevocadaEl is not null || autorizacion.AceptadoEl > ahoraUtc || autorizacion.VersionCondiciones != versionCondiciones || autorizacion.HuellaCondiciones != opciones.HuellaCondicionesRenovacion() || autorizacion.CuentaId != cuenta.Id
            || autorizacion.PeriodoContratadoId != reserva.PeriodoOrigenId || autorizacion.TarjetaPago is not { Estado: EstadoTarjetaPago.Activa, TarjetaProtegida: not null } || autorizacion.TarjetaPago.CuentaId != cuenta.Id
            || periodo is null || periodo.CuentaId != cuenta.Id || periodo.BloqueadoPorPago || periodo.Suscripcion.Estado != EstadoSuscripcion.Activa || periodo.Suscripcion.FechaInicio != periodo.Inicio || periodo.Suscripcion.FechaFin != periodo.Fin
            || periodo.Inicio > ahoraUtc || periodo.Fin <= ahoraUtc || periodo.Fin != reserva.InicioPropuesto || periodo.CodigoPlan != autorizacion.CodigoPlan || periodo.Ciclo != autorizacion.Ciclo || periodo.Moneda != autorizacion.Moneda || autorizacion.Moneda != "PEN"
            || reserva.Importe <= 0 || reserva.Importe > autorizacion.ImporteMaximo || intento.Orden is null || intento.Orden.CuentaId != cuenta.Id || intento.Orden.Importe != reserva.Importe || intento.Orden.PeriodoOrigenId != periodo.Id
            || intento.Orden.CodigoPlan != autorizacion.CodigoPlan || intento.Orden.Ciclo != autorizacion.Ciclo.ToString() || intento.Orden.PlanId != periodo.Suscripcion.PlanId || intento.Orden.CambioAlFinalizar != true
            || intento.Orden.InicioPropuesto != reserva.InicioPropuesto || intento.Orden.FinPropuesto != reserva.FinPropuesto || intento.Orden.CambioAceptadoPor != autorizacion.AceptadoPor || intento.AceptadoPor != autorizacion.AceptadoPor)
        {
            return null;
        }

        var titular = await db.CuentasUsuarios.AsNoTracking().Include(x => x.Usuario).FirstOrDefaultAsync(x => x.CuentaId == cuenta.Id && x.EsPropietario && x.Usuario.Activo && x.Usuario.IdPublico == autorizacion.AceptadoPor, cancellationToken);
        var posterior = await db.Set<PeriodoContratado>().AnyAsync(x => x.CuentaId == cuenta.Id && x.Id != periodo.Id && x.Fin > ahoraUtc && x.Inicio >= periodo.Fin, cancellationToken);
        var otroPago = await db.Set<IntentoPago>().AnyAsync(x => x.Id != intento.Id && x.Estado != EstadoIntentoPago.CerradoSinPago && x.Orden.CuentaId == cuenta.Id && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(t => t.PagoVerificadoId == p.Id)), cancellationToken);
        var voucher = await db.Set<VoucherTransferencia>().AnyAsync(x => x.CuentaId == cuenta.Id && x.PendienteRevision, cancellationToken);
        if (titular is null || string.IsNullOrWhiteSpace(titular.Usuario.Correo) || titular.Usuario.Correo.Length > 50 || posterior || otroPago || voucher)
        {
            return null;
        }

        var planId = periodo.Suscripcion.PlanId;
        var plan = db.Database.IsSqlServer()
            ? await db.Planes.FromSqlInterpolated($"SELECT * FROM [Plan] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {planId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Planes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
        if (plan is null || !plan.Activo || plan.Codigo != autorizacion.CodigoPlan || !Enum.IsDefined(periodo.Ciclo)
            || periodo.PropuestaPersonalizadaId is null && (plan.MaxEmpresas != periodo.MaxEmpresas || plan.MaxUsuarios != periodo.MaxUsuarios || plan.MaxComprobantesMes != periodo.MaxComprobantesMes || plan.PermiteApi != periodo.PermiteApi)
            || intento.Orden.NombrePlan != periodo.NombrePlan || intento.Orden.MaxEmpresas != periodo.MaxEmpresas || intento.Orden.MaxUsuarios != periodo.MaxUsuarios || intento.Orden.MaxComprobantesMes != periodo.MaxComprobantesMes || intento.Orden.PermiteApi != periodo.PermiteApi)
        {
            return null;
        }

        var precioNegociado = periodo.PropuestaPersonalizadaId is null ? (decimal?)null : CondicionesRenovacionPersonalizada.Precio(periodo, autorizacion.AceptadoPor);
        if (periodo.PropuestaPersonalizadaId is not null && precioNegociado is null)
        {
            return null;
        }

        var precio = precioNegociado ?? (periodo.Ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual);
        var fin = periodo.Ciclo == CicloFacturacion.Mensual ? periodo.Fin.AddMonths(1) : periodo.Fin.AddYears(1);
        var promocion = await new CuponesRepository(db).ObtenerPromocionPeriodoAsync(cuenta.Id, periodo.Id, cancellationToken);
        var descuento = promocion is null ? 0 : CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, precio, promocion.InicioUtc, periodo.Fin, fin).Descuento;
        if (precio != reserva.PrecioPeriodo || descuento != reserva.Descuento || precio - descuento != reserva.Importe || fin != reserva.FinPropuesto
            || intento.Orden.PrecioPeriodoPropuesto != precio || intento.Orden.CostoPropuesto != precio || intento.Orden.DescuentoPromocional != descuento)
        {
            return null;
        }

        if (db.Database.IsRelational())
        {
            var actualizado = await db.Set<IntentoPago>().Where(x => x.Id == intento.Id && x.Estado == EstadoIntentoPago.Reservado && x.ReferenciaProveedor == null)
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.Estado, EstadoIntentoPago.Preparando), cancellationToken);
            if (actualizado != 1)
            {
                return null;
            }
        }
        else
        {
            var seguimiento = await db.Set<IntentoPago>().SingleAsync(x => x.Id == intento.Id, cancellationToken);
            seguimiento.Estado = EstadoIntentoPago.Preparando;
        }
        db.Auditorias.Add(new Auditoria { CuentaId = cuenta.Id, UsuarioId = titular.UsuarioId, Accion = "suscripcion.renovacion.tomar-envio", Entidad = nameof(ReservaRenovacion), EntidadId = reserva.IdPublico.ToString(), Fecha = ahoraUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return new EnvioRenovacionReservado(intento.Id, intento.Orden.IdPublico, cuenta.Id, autorizacion.TarjetaPago.IdPublico, autorizacion.TarjetaPago.TarjetaProtegida, reserva.Importe, titular.Usuario.Correo);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<(IntentoPago Intento, bool Creado)> PrepararIntentoAsync(Guid reservaId, string versionCondiciones, DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (reservaId == Guid.Empty || (!opciones.RenovacionPublicada() || opciones.VersionCondicionesRenovacion != versionCondiciones))
        {
            return (null, false);
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("La preparación de renovación requiere SQL Server.");
        }

        var cuentaId = await db.Set<ReservaRenovacion>().AsNoTracking().Where(x => x.IdPublico == reservaId).Select(x => (int?)x.CuentaId).FirstOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return (null, false);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId.Value, cancellationToken);
        var reserva = await db.Set<ReservaRenovacion>().Include(x => x.IntentoPago).ThenInclude(x => x.Orden)
            .Include(x => x.AutorizacionRenovacion).ThenInclude(x => x.TarjetaPago)
            .Include(x => x.PeriodoOrigen).ThenInclude(x => x.Suscripcion).Include(x => x.PeriodoOrigen).ThenInclude(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud).SingleOrDefaultAsync(x => x.IdPublico == reservaId && x.CuentaId == cuentaId.Value, cancellationToken);
        if (reserva?.IntentoPago is not null)
        {
            return (reserva.IntentoPago, false);
        }

        var autorizacion = reserva?.AutorizacionRenovacion;
        var periodo = reserva?.PeriodoOrigen;
        if (cuenta is not { Activo: true } || reserva is null || autorizacion is null || autorizacion.RevocadaEl is not null || autorizacion.AceptadoEl > ahoraUtc || autorizacion.VersionCondiciones != versionCondiciones || autorizacion.HuellaCondiciones != opciones.HuellaCondicionesRenovacion()
            || autorizacion.CuentaId != cuenta.Id || autorizacion.PeriodoContratadoId != reserva.PeriodoOrigenId || autorizacion.TarjetaPago is not { Estado: EstadoTarjetaPago.Activa, TarjetaProtegida: not null } || autorizacion.TarjetaPago.CuentaId != cuenta.Id
            || periodo is null || periodo.CuentaId != cuenta.Id || periodo.BloqueadoPorPago || periodo.Suscripcion.Estado != EstadoSuscripcion.Activa || periodo.Suscripcion.FechaInicio != periodo.Inicio || periodo.Suscripcion.FechaFin != periodo.Fin
            || periodo.Inicio > ahoraUtc || periodo.Fin <= ahoraUtc || periodo.Fin != reserva.InicioPropuesto || reserva.FinPropuesto <= reserva.InicioPropuesto || periodo.CodigoPlan != autorizacion.CodigoPlan || periodo.Ciclo != autorizacion.Ciclo || periodo.Moneda != autorizacion.Moneda || autorizacion.Moneda != "PEN"
            || reserva.Importe <= 0 || reserva.Importe > autorizacion.ImporteMaximo)
        {
            return (null, false);
        }

        var titular = await db.CuentasUsuarios.AsNoTracking().Include(x => x.Usuario).FirstOrDefaultAsync(x => x.CuentaId == cuenta.Id && x.EsPropietario && x.Usuario.Activo && x.Usuario.IdPublico == autorizacion.AceptadoPor, cancellationToken);
        var posterior = await db.Set<PeriodoContratado>().AnyAsync(x => x.CuentaId == cuenta.Id && x.Id != periodo.Id && x.Fin > ahoraUtc && x.Inicio >= periodo.Fin, cancellationToken);
        var pagoPendiente = await db.Set<IntentoPago>().AnyAsync(x => x.Estado != EstadoIntentoPago.CerradoSinPago && x.Orden.CuentaId == cuenta.Id && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(t => t.PagoVerificadoId == p.Id)), cancellationToken);
        var voucherPendiente = await db.Set<VoucherTransferencia>().AnyAsync(x => x.CuentaId == cuenta.Id && x.PendienteRevision, cancellationToken);
        if (titular is null || posterior || pagoPendiente || voucherPendiente)
        {
            return (null, false);
        }

        var planId = periodo.Suscripcion.PlanId;
        var plan = db.Database.IsSqlServer()
            ? await db.Planes.FromSqlInterpolated($"SELECT * FROM [Plan] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {planId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Planes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
        if (plan is null || !plan.Activo || plan.Codigo != autorizacion.CodigoPlan || !Enum.IsDefined(periodo.Ciclo)
            || periodo.PropuestaPersonalizadaId is null && (plan.MaxEmpresas != periodo.MaxEmpresas || plan.MaxUsuarios != periodo.MaxUsuarios || plan.MaxComprobantesMes != periodo.MaxComprobantesMes || plan.PermiteApi != periodo.PermiteApi))
        {
            return (null, false);
        }

        var precioNegociado = periodo.PropuestaPersonalizadaId is null ? (decimal?)null : CondicionesRenovacionPersonalizada.Precio(periodo, autorizacion.AceptadoPor);
        if (periodo.PropuestaPersonalizadaId is not null && precioNegociado is null)
        {
            return (null, false);
        }

        var precio = precioNegociado ?? (periodo.Ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual);
        var fin = periodo.Ciclo == CicloFacturacion.Mensual ? periodo.Fin.AddMonths(1) : periodo.Fin.AddYears(1);
        var promocion = await new CuponesRepository(db).ObtenerPromocionPeriodoAsync(cuenta.Id, periodo.Id, cancellationToken);
        var descuento = promocion is null ? 0 : CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, precio, promocion.InicioUtc, periodo.Fin, fin).Descuento;
        if (precio != reserva.PrecioPeriodo || descuento != reserva.Descuento || precio - descuento != reserva.Importe || fin != reserva.FinPropuesto)
        {
            return (null, false);
        }

        var orden = new OrdenContratacion { CuentaId = cuenta.Id, PlanId = plan.Id, CodigoPlan = plan.Codigo, NombrePlan = periodo.PropuestaPersonalizadaId is null ? plan.Nombre : periodo.NombrePlan, Ciclo = periodo.Ciclo.ToString(), Importe = reserva.Importe, ClaveIdempotencia = reserva.IdPublico, PeriodoOrigenId = periodo.Id, CambioAlFinalizar = true, InicioPropuesto = reserva.InicioPropuesto, FinPropuesto = reserva.FinPropuesto, CreditoPropuesto = 0, CostoPropuesto = precio, PrecioPeriodoPropuesto = precio, DescuentoPromocional = descuento, CotizacionVenceEl = periodo.Fin, CambioAceptadoPor = autorizacion.AceptadoPor, CambioAceptadoEl = autorizacion.AceptadoEl, MaxEmpresas = periodo.PropuestaPersonalizadaId is null ? plan.MaxEmpresas : periodo.MaxEmpresas, MaxUsuarios = periodo.PropuestaPersonalizadaId is null ? plan.MaxUsuarios : periodo.MaxUsuarios, MaxComprobantesMes = periodo.PropuestaPersonalizadaId is null ? plan.MaxComprobantesMes : periodo.MaxComprobantesMes, PermiteApi = periodo.PropuestaPersonalizadaId is null ? plan.PermiteApi : periodo.PermiteApi };
        var intento = new IntentoPago { Orden = orden, Medio = MedioIntentoPago.CargoRecurrente, Estado = EstadoIntentoPago.Reservado, ExpiraEl = periodo.Fin, AceptadoPor = autorizacion.AceptadoPor, AceptadoEl = ahoraUtc };
        reserva.IntentoPago = intento;
        db.Auditorias.Add(new Auditoria { CuentaId = cuenta.Id, UsuarioId = titular.UsuarioId, Accion = "suscripcion.renovacion.preparar", Entidad = nameof(ReservaRenovacion), EntidadId = reserva.IdPublico.ToString(), Fecha = ahoraUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return (intento, true);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ReservaRenovacion> ReservarAsync(Guid autorizacionId, string versionCondiciones, DateTime ahoraUtc, TimeSpan anticipacion, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (autorizacionId == Guid.Empty || (!opciones.RenovacionPublicada() || opciones.VersionCondicionesRenovacion != versionCondiciones) || anticipacion <= TimeSpan.Zero || anticipacion > TimeSpan.FromDays(31))
        {
            return null;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("La reserva de renovación requiere SQL Server.");
        }

        var cuentaId = await db.Set<AutorizacionRenovacion>().AsNoTracking().Where(x => x.IdPublico == autorizacionId).Select(x => (int?)x.CuentaId).FirstOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return null;
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId.Value, cancellationToken);
        var autorizacion = await db.Set<AutorizacionRenovacion>().AsNoTracking().Include(x => x.TarjetaPago).Include(x => x.PeriodoContratado).ThenInclude(x => x.Suscripcion).ThenInclude(x => x.Plan).Include(x => x.PeriodoContratado).ThenInclude(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud)
            .SingleOrDefaultAsync(x => x.IdPublico == autorizacionId && x.CuentaId == cuentaId.Value, cancellationToken);
        var periodo = autorizacion?.PeriodoContratado;
        if (cuenta is null || !cuenta.Activo || autorizacion is null || autorizacion.RevocadaEl is not null || autorizacion.AceptadoEl > ahoraUtc || autorizacion.VersionCondiciones != versionCondiciones || autorizacion.HuellaCondiciones != opciones.HuellaCondicionesRenovacion()
            || autorizacion.TarjetaPago is not { Estado: EstadoTarjetaPago.Activa, TarjetaProtegida: not null } || autorizacion.TarjetaPago.CuentaId != cuenta.Id
            || periodo is null || periodo.CuentaId != cuenta.Id || periodo.BloqueadoPorPago || periodo.Suscripcion.Estado != EstadoSuscripcion.Activa
            || periodo.Suscripcion.FechaInicio != periodo.Inicio || periodo.Suscripcion.FechaFin != periodo.Fin || periodo.Inicio > ahoraUtc || periodo.Fin <= ahoraUtc || periodo.Fin - ahoraUtc > anticipacion
            || periodo.CodigoPlan != autorizacion.CodigoPlan || periodo.Ciclo != autorizacion.Ciclo || periodo.Moneda != autorizacion.Moneda)
        {
            return null;
        }

        var titularActivo = await db.CuentasUsuarios.AnyAsync(x => x.CuentaId == cuenta.Id && x.EsPropietario && x.Usuario.IdPublico == autorizacion.AceptadoPor && x.Usuario.Activo, cancellationToken);
        var posterior = await db.Set<PeriodoContratado>().AnyAsync(x => x.CuentaId == cuenta.Id && x.Id != periodo.Id && x.Fin > ahoraUtc && x.Inicio >= periodo.Fin, cancellationToken);
        var pagoPendiente = await db.Set<IntentoPago>().AnyAsync(x => x.Estado != EstadoIntentoPago.CerradoSinPago && x.Orden.CuentaId == cuenta.Id && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(t => t.PagoVerificadoId == p.Id)), cancellationToken);
        var voucherPendiente = await db.Set<VoucherTransferencia>().AnyAsync(x => x.CuentaId == cuenta.Id && x.PendienteRevision, cancellationToken);
        if (!titularActivo || posterior || voucherPendiente)
        {
            return null;
        }

        var existente = await db.Set<ReservaRenovacion>().AsNoTracking().FirstOrDefaultAsync(x => x.PeriodoOrigenId == periodo.Id, cancellationToken);
        if (existente is not null)
        {
            return existente.AutorizacionRenovacionId == autorizacion.Id ? existente : null;
        }

        if (pagoPendiente)
        {
            return null;
        }

        var planId = periodo.Suscripcion.PlanId;
        var plan = db.Database.IsSqlServer()
            ? await db.Planes.FromSqlInterpolated($"SELECT * FROM [Plan] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {planId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Planes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
        if (plan is null || !plan.Activo || plan.Codigo != autorizacion.CodigoPlan)
        {
            return null;
        }

        var precioNegociado = periodo.PropuestaPersonalizadaId is null ? (decimal?)null : CondicionesRenovacionPersonalizada.Precio(periodo, autorizacion.AceptadoPor);
        if (periodo.PropuestaPersonalizadaId is not null && precioNegociado is null)
        {
            return null;
        }

        var precio = precioNegociado ?? (periodo.Ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual);
        if (precio <= 0 || !Enum.IsDefined(periodo.Ciclo))
        {
            return null;
        }

        var fin = periodo.Ciclo == CicloFacturacion.Mensual ? periodo.Fin.AddMonths(1) : periodo.Fin.AddYears(1);
        var promocion = await new CuponesRepository(db).ObtenerPromocionPeriodoAsync(cuenta.Id, periodo.Id, cancellationToken);
        var descuento = promocion is null ? 0 : CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, precio, promocion.InicioUtc, periodo.Fin, fin).Descuento;
        var importe = precio - descuento;
        if (importe < 0 || importe > autorizacion.ImporteMaximo)
        {
            return null;
        }

        var reserva = new ReservaRenovacion { CuentaId = cuenta.Id, AutorizacionRenovacionId = autorizacion.Id, PeriodoOrigenId = periodo.Id, InicioPropuesto = periodo.Fin, FinPropuesto = fin, PrecioPeriodo = precio, Descuento = descuento, Importe = importe, ReservadaEl = ahoraUtc };
        db.Add(reserva);
        db.Auditorias.Add(new Auditoria { CuentaId = cuenta.Id, Accion = "suscripcion.renovacion.reservar", Entidad = nameof(ReservaRenovacion), EntidadId = reserva.IdPublico.ToString(), Fecha = ahoraUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return reserva;
    }
}