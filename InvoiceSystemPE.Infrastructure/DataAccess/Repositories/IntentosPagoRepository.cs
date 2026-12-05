using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Reserva los intentos con un índice único por orden.</summary>
public sealed class IntentosPagoRepository(AppDbContext db, TimeProvider reloj = null) : IRepositorioIntentosPago
{
    /// <inheritdoc />
    public Task<OrdenContratacion> ObtenerOrdenAsync(int cuentaId, Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Set<OrdenContratacion>().AsNoTracking().Include(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.IdPublico == idPublico, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IntentoPago> ObtenerAsync(long ordenId, CancellationToken cancellationToken = default)
    {
        return db.Set<IntentoPago>().FirstOrDefaultAsync(x => x.OrdenContratacionId == ordenId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IntentoPago> ObtenerPorReferenciaAsync(string referencia, CancellationToken cancellationToken = default)
    {
        return db.Set<IntentoPago>().Include(x => x.Orden).FirstOrDefaultAsync(x => x.ReferenciaProveedor == referencia, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IntentoPago> ObtenerPorOrdenPublicaAsync(Guid ordenId, CancellationToken cancellationToken = default)
    {
        return db.Set<IntentoPago>().Include(x => x.Orden).FirstOrDefaultAsync(x => x.Orden.IdPublico == ordenId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IntentoPago> ObtenerPorTransaccionIzipayAsync(string transaccion, CancellationToken cancellationToken = default)
    {
        return db.Set<IntentoPago>().AsNoTracking().Include(x => x.Orden).Include(x => x.SesionIzipay)
            .FirstOrDefaultAsync(x => x.Medio == MedioIntentoPago.Izipay && x.SesionIzipay.Transaccion == transaccion, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> VincularReferenciaConciliadaAsync(long intentoId, string referencia, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<IntentoPago>().Where(x => x.Id == intentoId && x.Medio != MedioIntentoPago.Izipay && (x.Estado == EstadoIntentoPago.ResultadoDesconocido || x.Estado == EstadoIntentoPago.Preparando) && x.ReferenciaProveedor == null);
        if (db.Database.IsRelational())
        {
            try
            {
                var actualizado = await consulta.ExecuteUpdateAsync(x => x.SetProperty(i => i.ReferenciaProveedor, referencia).SetProperty(i => i.Estado, EstadoIntentoPago.Preparado), cancellationToken) == 1;
                var seguimiento = db.ChangeTracker.Entries<IntentoPago>().FirstOrDefault(x => x.Entity.Id == intentoId);
                if (actualizado && seguimiento is not null)
                {
                    await seguimiento.ReloadAsync(cancellationToken);
                }

                return actualizado;
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 2601 or 2627)
            {
                return false;
            }
        }

        var intento = await consulta.FirstOrDefaultAsync(cancellationToken);
        if (intento is null || await db.Set<IntentoPago>().AnyAsync(x => x.ReferenciaProveedor == referencia, cancellationToken))
        {
            return false;
        }

        intento.ReferenciaProveedor = referencia;
        intento.Estado = EstadoIntentoPago.Preparado;
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ResultadoReservaPago> ReservarAsync(int cuentaId, IntentoPago intento, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("La reserva de pagos requiere SQL Server.");
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        if (cuenta is null || !cuenta.Activo)
        {
            throw new InvalidOperationException("La cuenta no está disponible para reservar el pago.");
        }

        var propietarioVigente = intento.AceptadoPor is not null && await db.CuentasUsuarios.AnyAsync(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.Activo && x.Usuario.IdPublico == intento.AceptadoPor, cancellationToken);
        if (!propietarioVigente)
        {
            return ResultadoReservaPago.ExisteOtraOrdenPendiente;
        }

        var mismaOrden = await db.Set<IntentoPago>().AnyAsync(x => x.OrdenContratacionId == intento.OrdenContratacionId && x.Orden.CuentaId == cuentaId, cancellationToken);
        if (mismaOrden)
        {
            return ResultadoReservaPago.ExisteMismaOrden;
        }

        var redencion = await db.Set<RedencionCupon>().AsNoTracking().FirstOrDefaultAsync(x => x.OrdenId == intento.OrdenContratacionId && x.CuentaId == cuentaId, cancellationToken);
        CuponPromocional cupon = null;
        if (redencion is not null)
        {
            cupon = db.Database.IsSqlServer()
                ? await db.Set<CuponPromocional>().FromSqlInterpolated($"SELECT * FROM [CuponPromocional] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {redencion.CuponId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
                : await db.Set<CuponPromocional>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == redencion.CuponId, cancellationToken);
        }

        var otraPendiente = await db.Set<IntentoPago>().AnyAsync(x => x.Estado != EstadoIntentoPago.CerradoSinPago && x.Orden.CuentaId == cuentaId && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(periodo => periodo.PagoVerificadoId == p.Id)), cancellationToken);
        var transferenciaPendiente = await db.Set<VoucherTransferencia>().AnyAsync(x => x.CuentaId == cuentaId && x.PendienteRevision, cancellationToken);
        var orden = await db.Set<OrdenContratacion>().AsNoTracking().Include(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud).FirstOrDefaultAsync(x => x.Id == intento.OrdenContratacionId && x.CuentaId == cuentaId, cancellationToken);
        var suscripcion = await db.Suscripciones.AsNoTracking().Include(x => x.PeriodoContratado).Where(x => x.CuentaId == cuentaId).OrderByDescending(x => x.FechaInicio).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (orden is null)
        {
            throw new InvalidOperationException("La orden no pertenece a la cuenta.");
        }

        if (orden.CambioAlFinalizar == false && orden.PeriodoOrigenId is { } origenId && await new SuscripcionesRepository(db).CreditoObservadoAsync(cuentaId, origenId, cancellationToken))
        {
            return ResultadoReservaPago.ExisteOtraOrdenPendiente;
        }

        var ahora = (reloj ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        if (intento.Medio == MedioIntentoPago.Izipay)
        {
            var sesion = intento.SesionIzipay;
            if (intento.Estado != EstadoIntentoPago.Preparando || intento.ReferenciaProveedor is not null || sesion is null || sesion.IntentoPagoId != 0
                || !IdentificadorIzipayValido(sesion.Transaccion, 5, 40) || !IdentificadorIzipayValido(sesion.NumeroOrden, 5, 15) || sesion.ExpiraEl <= ahora || sesion.ExpiraEl > intento.ExpiraEl)
            {
                return ResultadoReservaPago.ExisteOtraOrdenPendiente;
            }
        }
        else if (intento.SesionIzipay is not null)
        {
            return ResultadoReservaPago.ExisteOtraOrdenPendiente;
        }

        var plan = await db.Planes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == orden.PlanId && x.Activo, cancellationToken);
        var precio = orden.Ciclo == CicloFacturacion.Mensual.ToString() ? plan?.PrecioMensual : plan?.PrecioAnual;
        var planInicialValido = orden.PeriodoOrigenId is not null || orden.PropuestaPersonalizadaId is not null || redencion is not null
            || Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var cicloInicial) && Enum.IsDefined(cicloInicial) && plan is not null && precio == orden.Importe && plan.Codigo == orden.CodigoPlan;
        var cambioValido = orden.PeriodoOrigenId is not null && orden.CambioAceptadoPor == intento.AceptadoPor && orden.CambioAceptadoEl is not null && orden.CambioAceptadoEl <= ahora
            && intento.AceptadoEl is not null && orden.CotizacionVenceEl > ahora && suscripcion?.Estado == EstadoSuscripcion.Activa
            && suscripcion.PeriodoContratado is { BloqueadoPorPago: false } periodo && periodo.Id == orden.PeriodoOrigenId
            && suscripcion.FechaInicio == periodo.Inicio && suscripcion.FechaFin == periodo.Fin && periodo.Fin > ahora
            && (orden.PropuestaPersonalizadaId is not null ? intento.AceptadoPor is not null && ValidadorOrdenPersonalizada.Coincide(orden, intento.AceptadoPor.Value, ahora) && ValidadorOrdenPersonalizada.CoincideConPeriodo(orden, periodo)
                : plan is not null && plan.Codigo == orden.CodigoPlan && plan.Nombre == orden.NombrePlan && precio == orden.PrecioPeriodoPropuesto
                    && plan.MaxEmpresas == orden.MaxEmpresas && plan.MaxUsuarios == orden.MaxUsuarios && plan.MaxComprobantesMes == orden.MaxComprobantesMes && plan.PermiteApi == orden.PermiteApi);
        var promocionValida = redencion is null || orden.PeriodoOrigenId is null && redencion.Estado == EstadoRedencionCupon.Reservada
            && redencion.ReservaVenceEl > ahora && intento.ExpiraEl == redencion.ReservaVenceEl && cupon is { Activo: true }
            && (cupon.CuentaId == null || cupon.CuentaId == cuentaId) && (cupon.PlanId == null || cupon.PlanId == orden.PlanId)
            && plan is not null && precio == orden.Importe + redencion.Descuento && plan.Codigo == orden.CodigoPlan
            && plan.MaxEmpresas == orden.MaxEmpresas && plan.MaxUsuarios == orden.MaxUsuarios && plan.MaxComprobantesMes == orden.MaxComprobantesMes && plan.PermiteApi == orden.PermiteApi;
        if (orden.PropuestaPersonalizadaId is not null && (intento.Medio is not (MedioIntentoPago.Orden or MedioIntentoPago.CargoTokenizado) || intento.AceptadoPor is null || !ValidadorOrdenPersonalizada.Coincide(orden, intento.AceptadoPor.Value, ahora) || intento.ExpiraEl > orden.PropuestaPersonalizada.VenceEl || redencion is not null) || !planInicialValido || !promocionValida || otraPendiente || transferenciaPendiente || suscripcion is null || (orden.PeriodoOrigenId is null ? suscripcion.Estado != EstadoSuscripcion.Prueba : !cambioValido))
        {
            return ResultadoReservaPago.ExisteOtraOrdenPendiente;
        }

        if (orden.PeriodoOrigenId is not null || redencion is not null)
        {
            intento.AceptadoEl = ahora;
        }

        db.Set<IntentoPago>().Add(intento);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (intento.Medio == MedioIntentoPago.Izipay && ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            db.Entry(intento.SesionIzipay).State = EntityState.Detached;
            db.Entry(intento).State = EntityState.Detached;
            return ResultadoReservaPago.ExisteOtraOrdenPendiente;
        }

        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return ResultadoReservaPago.Creada;
    }

    /// <inheritdoc />
    public async Task<bool> FinalizarSesionIzipayAsync(long intentoId, string transaccion, bool sesionRecibida, CancellationToken cancellationToken = default)
    {
        if (!IdentificadorIzipayValido(transaccion, 5, 40))
        {
            return false;
        }

        var consulta = db.Set<IntentoPago>().Where(x => x.Id == intentoId && x.Medio == MedioIntentoPago.Izipay && x.Estado == EstadoIntentoPago.Preparando && x.SesionIzipay.Transaccion == transaccion);
        var estado = sesionRecibida ? EstadoIntentoPago.Preparado : EstadoIntentoPago.ResultadoDesconocido;
        if (db.Database.IsRelational())
        {
            var actualizado = await consulta.ExecuteUpdateAsync(x => x.SetProperty(i => i.Estado, estado), cancellationToken) == 1;
            var seguimiento = db.ChangeTracker.Entries<IntentoPago>().FirstOrDefault(x => x.Entity.Id == intentoId);
            if (seguimiento is not null)
            {
                await seguimiento.ReloadAsync(cancellationToken);
            }

            return actualizado;
        }

        var intento = await consulta.SingleOrDefaultAsync(cancellationToken);
        if (intento is null)
        {
            return false;
        }

        intento.Estado = estado;
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <inheritdoc />
    public async Task<IntentoPago> FinalizarPreparacionAsync(long intentoId, string referencia, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<IntentoPago>().Where(x => x.Id == intentoId && x.Medio != MedioIntentoPago.Izipay && x.Estado == EstadoIntentoPago.Preparando && x.ReferenciaProveedor == null);
        var estado = referencia is null ? EstadoIntentoPago.ResultadoDesconocido : EstadoIntentoPago.Preparado;
        if (db.Database.IsRelational())
        {
            try
            {
                await consulta.ExecuteUpdateAsync(x => x.SetProperty(i => i.ReferenciaProveedor, referencia).SetProperty(i => i.Estado, estado), cancellationToken);
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 2601 or 2627)
            {
                await consulta.ExecuteUpdateAsync(x => x.SetProperty(i => i.Estado, EstadoIntentoPago.ResultadoDesconocido), cancellationToken);
            }
        }
        else
        {
            var actual = await consulta.FirstOrDefaultAsync(cancellationToken);
            if (actual is not null)
            {
                if (referencia is not null && await db.Set<IntentoPago>().AnyAsync(x => x.Id != intentoId && x.ReferenciaProveedor == referencia, cancellationToken))
                {
                    referencia = null;
                    estado = EstadoIntentoPago.ResultadoDesconocido;
                }

                actual.ReferenciaProveedor = referencia;
                actual.Estado = estado;
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        var seguimiento = db.ChangeTracker.Entries<IntentoPago>().FirstOrDefault(x => x.Entity.Id == intentoId);
        if (seguimiento is not null)
        {
            await seguimiento.ReloadAsync(cancellationToken);
        }

        return await db.Set<IntentoPago>().FirstOrDefaultAsync(x => x.Id == intentoId, cancellationToken)
            ?? throw new InvalidOperationException("El intento de pago ya no existe.");
    }
    private static bool IdentificadorIzipayValido(string valor, int minimo, int maximo)
    {
        return valor is not null && valor.Length >= minimo && valor.Length <= maximo && valor.All(char.IsAsciiLetterOrDigit);
    }

    /// <inheritdoc />
    public async Task<bool> MarcarRequiereAutenticacionAsync(long intentoId, string huella, CancellationToken cancellationToken = default)
    {
        if (huella is not { Length: 64 })
        {
            return false;
        }

        var consulta = db.Set<IntentoPago>().Where(x => x.Id == intentoId && x.Medio == MedioIntentoPago.CargoTokenizado && x.Estado == EstadoIntentoPago.Preparando && x.ReferenciaProveedor == null);
        if (db.Database.IsRelational())
        {
            return await consulta.ExecuteUpdateAsync(x => x.SetProperty(i => i.Estado, EstadoIntentoPago.RequiereAutenticacion).SetProperty(i => i.HuellaAutenticacion, huella), cancellationToken) == 1;
        }

        var intento = await consulta.FirstOrDefaultAsync(cancellationToken);
        if (intento is null)
        {
            return false;
        }

        intento.Estado = EstadoIntentoPago.RequiereAutenticacion;
        intento.HuellaAutenticacion = huella;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<bool> TomarContinuacionAutenticacionAsync(int cuentaId, int empresaId, Guid usuarioIdPublico, long intentoId, string huella, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (huella is not { Length: 64 } || cuentaId <= 0 || empresaId <= 0 || usuarioIdPublico == Guid.Empty)
        {
            return false;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("La continuación de pagos requiere SQL Server.");
        }

        // El bloqueo de cuenta serializa la toma con las operaciones que cambian accesos, pagos y órdenes.
        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuentaActiva = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").AsNoTracking().AnyAsync(x => x.Activo, cancellationToken)
            : await db.Cuentas.AsNoTracking().AnyAsync(x => x.Id == cuentaId && x.Activo, cancellationToken);
        var empresaActiva = await db.Empresas.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.Id == empresaId && x.CuentaId == cuentaId && x.Activo, cancellationToken);
        var propietarioVigente = await db.CuentasUsuarios.AsNoTracking().AnyAsync(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.Activo && x.Usuario.IdPublico == usuarioIdPublico, cancellationToken);
        if (!cuentaActiva || !empresaActiva || !propietarioVigente)
        {
            return false;
        }

        // También se bloquea el intento antes de leer la hora: puede estar ocupado por una actualización concurrente.
        if (db.Database.IsSqlServer())
        {
            await db.Set<IntentoPago>().FromSqlInterpolated($"SELECT * FROM [IntentoPago] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {intentoId}")
                .AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        }
        // Se obtiene la hora después de esperar el bloqueo, para no aceptar un intento vencido durante la espera.
        var ahora = (reloj ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        var consulta = db.Set<IntentoPago>().Where(x => x.Id == intentoId && x.Orden.CuentaId == cuentaId && x.AceptadoPor == usuarioIdPublico
            && x.Medio == MedioIntentoPago.CargoTokenizado && x.Estado == EstadoIntentoPago.RequiereAutenticacion
            && x.ReferenciaProveedor == null && x.HuellaAutenticacion == huella && x.ExpiraEl > ahora
            && (x.Orden.PeriodoOrigenId == null || x.Orden.CotizacionVenceEl > ahora)
            && (x.Orden.PropuestaPersonalizadaId == null || x.Orden.PropuestaPersonalizada.VenceEl > ahora));
        bool actualizada;
        if (db.Database.IsRelational())
        {
            actualizada = await consulta.ExecuteUpdateAsync(x => x.SetProperty(i => i.Estado, EstadoIntentoPago.Preparando), cancellationToken) == 1;
        }
        else
        {
            var intento = await consulta.FirstOrDefaultAsync(cancellationToken);
            if (intento is null)
            {
                return false;
            }

            intento.Estado = EstadoIntentoPago.Preparando;
            await db.SaveChangesAsync(cancellationToken);
            actualizada = true;
        }

        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return actualizada;
    }
    /// <inheritdoc />
    public async Task<ResultadoCierreIntento> CerrarSinPagoAsync(Guid ordenId, Guid operadorId, string motivo, TimeSpan gracia, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("El cierre de intentos requiere SQL Server.");
        }

        var cuentaId = await db.Set<OrdenContratacion>().AsNoTracking().Where(x => x.IdPublico == ordenId).Select(x => (int?)x.CuentaId).FirstOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return ResultadoCierreIntento.NoEncontrado;
        }

        // El mismo bloqueo de cuenta que usan reservas, pagos y vouchers: nada puede reservar o aplicar en paralelo.
        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (db.Database.IsSqlServer())
        {
            await db.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId.Value}").AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        }

        var operador = await db.Usuarios.AsNoTracking().Where(x => x.IdPublico == operadorId && x.Activo && x.MfaHabilitado).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (operador is null)
        {
            return ResultadoCierreIntento.OperadorNoValido;
        }

        var intento = await db.Set<IntentoPago>().Include(x => x.SesionIzipay).Include(x => x.Orden).FirstOrDefaultAsync(x => x.Orden.IdPublico == ordenId, cancellationToken);
        if (intento is null)
        {
            return ResultadoCierreIntento.NoEncontrado;
        }

        if (intento.Estado is not (EstadoIntentoPago.Preparando or EstadoIntentoPago.Preparado or EstadoIntentoPago.ResultadoDesconocido or EstadoIntentoPago.RequiereAutenticacion))
        {
            return ResultadoCierreIntento.EstadoNoPermitido;
        }

        if (await db.Set<PagoVerificado>().AnyAsync(x => x.IntentoPagoId == intento.Id, cancellationToken))
        {
            return ResultadoCierreIntento.TienePago;
        }

        var ultimoCobroPosible = intento.SesionIzipay is { } sesion && sesion.ExpiraEl > intento.ExpiraEl ? sesion.ExpiraEl : intento.ExpiraEl;
        if (ultimoCobroPosible + gracia > ahoraUtc)
        {
            return ResultadoCierreIntento.NoVencido;
        }

        var anterior = intento.Estado;
        intento.Estado = EstadoIntentoPago.CerradoSinPago;
        db.Auditorias.Add(new Auditoria
        {
            CuentaId = cuentaId,
            UsuarioId = operador,
            Accion = Common.Seguridad.AccionesAuditoria.IntentoCerradoSinPago,
            Entidad = nameof(IntentoPago),
            EntidadId = intento.IdPublico.ToString(),
            Fecha = ahoraUtc,
            Detalle = System.Text.Json.JsonSerializer.Serialize(new { Medio = intento.Medio.ToString(), Anterior = anterior.ToString(), Motivo = motivo })
        });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return ResultadoCierreIntento.Cerrado;
    }
}