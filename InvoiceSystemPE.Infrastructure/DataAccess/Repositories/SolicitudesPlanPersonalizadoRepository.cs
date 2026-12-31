using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persiste solicitudes comerciales con exclusión por cuenta.</summary>
public sealed class SolicitudesPlanPersonalizadoRepository(AppDbContext db) : IRepositorioSolicitudesPlanPersonalizado
{
    /// <inheritdoc />
    public async Task<SolicitudPlanPersonalizado> RegistrarAsync(SolicitudPlanPersonalizado solicitud, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message047);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {solicitud.CuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == solicitud.CuentaId, cancellationToken);
        if (cuenta is null || !cuenta.Activo)
        {
            return null;
        }

        var propietario = await db.CuentasUsuarios.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.CuentaId == solicitud.CuentaId && x.EsPropietario && x.Usuario.IdPublico == solicitud.SolicitadoPor && x.Usuario.Activo, cancellationToken);
        if (propietario is null)
        {
            return null;
        }

        var existente = await db.Set<SolicitudPlanPersonalizado>().AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == solicitud.CuentaId && x.ClaveIdempotencia == solicitud.ClaveIdempotencia, cancellationToken);
        if (existente is not null)
        {
            return existente;
        }

        db.Add(solicitud);
        db.Auditorias.Add(new Auditoria { CuentaId = solicitud.CuentaId, UsuarioId = propietario.UsuarioId, Accion = "suscripcion.plan-personalizado.solicitar", Entidad = nameof(SolicitudPlanPersonalizado), EntidadId = solicitud.IdPublico.ToString(), Fecha = solicitud.SolicitadoEl });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return solicitud;
    }

    /// <inheritdoc />
    public async Task<bool> CerrarAsync(Guid solicitudId, Guid operadorId, string motivo, DateTime ahora, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message048);
        }

        var cuentaId = await db.Set<SolicitudPlanPersonalizado>().Where(x => x.IdPublico == solicitudId).Select(x => (int?)x.CuentaId).SingleOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return false;
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId.Value, cancellationToken);
        var solicitud = await db.Set<SolicitudPlanPersonalizado>().SingleOrDefaultAsync(x => x.IdPublico == solicitudId && x.CuentaId == cuentaId.Value, cancellationToken);
        var operador = await db.Usuarios.SingleOrDefaultAsync(x => x.IdPublico == operadorId && x.Activo && x.MfaHabilitado, cancellationToken);
        var autorizado = operador is not null && await db.Set<PermisoPlataformaUsuario>().AnyAsync(x => x.UsuarioId == operador.Id && x.Usuario.Activo && x.Usuario.MfaHabilitado && x.Activo && x.Codigo == PermisosPlataforma.PagosConfigurar && (x.ExpiraEl == null || x.ExpiraEl > DateTime.UtcNow), cancellationToken);
        if (cuenta is null || solicitud is null || !autorizado || solicitud.RetiradaEl is not null || solicitud.CerradaEl is not null
            || await db.Set<PropuestaPlanPersonalizado>().AnyAsync(x => x.SolicitudId == solicitud.Id && x.AceptadoEl != null, cancellationToken))
        {
            return false;
        }

        solicitud.CerradaEl = ahora;
        solicitud.CerradaPor = operadorId;
        solicitud.MotivoCierre = motivo;
        db.Auditorias.Add(new Auditoria { CuentaId = cuenta.Id, UsuarioId = operador.Id, Accion = "plataforma.plan-personalizado.cerrar", Entidad = nameof(SolicitudPlanPersonalizado), EntidadId = solicitudId.ToString(), Fecha = ahora });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> RetirarAsync(int cuentaId, Guid solicitudId, Guid usuarioId, DateTime ahora, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message049);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var propietario = await db.CuentasUsuarios.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.IdPublico == usuarioId && x.Usuario.Activo, cancellationToken);
        var solicitud = await db.Set<SolicitudPlanPersonalizado>().SingleOrDefaultAsync(x => x.CuentaId == cuentaId && x.IdPublico == solicitudId, cancellationToken);
        if (cuenta is not { Activo: true } || propietario is null || solicitud is null || solicitud.CerradaEl is not null || solicitud.RetiradaPor is not null && solicitud.RetiradaPor != usuarioId)
        {
            return false;
        }

        if (solicitud.RetiradaEl is not null)
        {
            return true;
        }

        if (await db.Set<PropuestaPlanPersonalizado>().AnyAsync(x => x.SolicitudId == solicitud.Id && x.AceptadoEl != null, cancellationToken))
        {
            return false;
        }

        solicitud.RetiradaEl = ahora;
        solicitud.RetiradaPor = usuarioId;
        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = propietario.UsuarioId, Accion = "suscripcion.plan-personalizado.retirar", Entidad = nameof(SolicitudPlanPersonalizado), EntidadId = solicitudId.ToString(), Fecha = ahora });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <inheritdoc />
    public async Task<PropuestaPlanPersonalizado> ProponerAsync(Guid solicitudId, PropuestaPlanPersonalizado propuesta, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message050);
        }

        var cuentaId = await db.Set<SolicitudPlanPersonalizado>().AsNoTracking().Where(x => x.IdPublico == solicitudId).Select(x => (int?)x.CuentaId).SingleOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return null;
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId.Value, cancellationToken);
        var solicitud = await db.Set<SolicitudPlanPersonalizado>().SingleOrDefaultAsync(x => x.IdPublico == solicitudId && x.CuentaId == cuentaId.Value, cancellationToken);
        var operador = await db.Usuarios.SingleOrDefaultAsync(x => x.IdPublico == propuesta.CreadoPor && x.Activo && x.MfaHabilitado, cancellationToken);
        var autorizado = operador is not null && await db.Set<PermisoPlataformaUsuario>().AnyAsync(x => x.UsuarioId == operador.Id && x.Usuario.Activo && x.Usuario.MfaHabilitado && x.Activo && x.Codigo == PermisosPlataforma.PagosConfigurar && (x.ExpiraEl == null || x.ExpiraEl > DateTime.UtcNow), cancellationToken);
        if (cuenta is not { Activo: true } || solicitud is null || solicitud.RetiradaEl is not null || solicitud.CerradaEl is not null || !autorizado || propuesta.VenceEl <= DateTime.UtcNow
            || !await db.Planes.AnyAsync(x => x.Id == propuesta.PlanBaseId && x.Activo && x.Codigo == propuesta.CodigoPlanBase && x.Nombre == propuesta.NombrePlanBase
                && (propuesta.Ciclo == InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual ? x.PrecioMensual > 0 : x.PrecioAnual > 0), cancellationToken))
        {
            return null;
        }

        var anterior = await db.Set<PropuestaPlanPersonalizado>().SingleOrDefaultAsync(x => x.SolicitudId == solicitud.Id && x.ReemplazadaEl == null, cancellationToken);
        if (anterior is not null && anterior.CreadoPor == propuesta.CreadoPor && anterior.PlanBaseId == propuesta.PlanBaseId && anterior.CodigoPlanBase == propuesta.CodigoPlanBase && anterior.NombrePlanBase == propuesta.NombrePlanBase && anterior.Precio == propuesta.Precio && anterior.PrecioRenovacion == propuesta.PrecioRenovacion && anterior.Moneda == propuesta.Moneda && anterior.Ciclo == propuesta.Ciclo && anterior.MaxEmpresas == propuesta.MaxEmpresas && anterior.MaxUsuarios == propuesta.MaxUsuarios && anterior.MaxComprobantes == propuesta.MaxComprobantes && anterior.PermiteApi == propuesta.PermiteApi && anterior.Condiciones == propuesta.Condiciones && anterior.VenceEl == propuesta.VenceEl)
        {
            return anterior;
        }

        if (anterior?.AceptadoEl is not null)
        {
            return null;
        }

        propuesta.Version = (anterior?.Version ?? 0) + 1;
        if (anterior is not null)
        {
            anterior.ReemplazadaEl = propuesta.CreadoEl;
            await db.SaveChangesAsync(cancellationToken);
        }

        propuesta.SolicitudId = solicitud.Id;
        db.Add(propuesta);
        db.Auditorias.Add(new Auditoria { CuentaId = solicitud.CuentaId, UsuarioId = operador.Id, Accion = "plataforma.plan-personalizado.proponer", Entidad = nameof(PropuestaPlanPersonalizado), EntidadId = propuesta.IdPublico.ToString(), Fecha = propuesta.CreadoEl });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return propuesta;
    }

    /// <inheritdoc />
    public Task<PropuestaPlanPersonalizado> ObtenerPropuestaAsync(int cuentaId, Guid solicitudId, CancellationToken cancellationToken = default)
    {
        return db.Set<PropuestaPlanPersonalizado>().AsNoTracking().Include(x => x.Solicitud).FirstOrDefaultAsync(x => x.Solicitud.IdPublico == solicitudId && x.Solicitud.CuentaId == cuentaId && x.ReemplazadaEl == null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PropuestaPlanPersonalizado>> HistorialPropuestasAsync(int cuentaId, Guid solicitudId, int antesVersion, int limite, CancellationToken cancellationToken = default)
    {
        return await db.Set<PropuestaPlanPersonalizado>().AsNoTracking().Where(x => x.Solicitud.CuentaId == cuentaId && x.Solicitud.IdPublico == solicitudId && (antesVersion == 0 || x.Version < antesVersion)).OrderByDescending(x => x.Version).Take(limite).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PropuestaPlanPersonalizado> AceptarPropuestaAsync(int cuentaId, Guid propuestaId, Guid usuarioId, DateTime ahora, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message051);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var propietario = await db.CuentasUsuarios.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.IdPublico == usuarioId && x.Usuario.Activo, cancellationToken);
        var propuesta = await db.Set<PropuestaPlanPersonalizado>().Include(x => x.Solicitud).SingleOrDefaultAsync(x => x.IdPublico == propuestaId && x.Solicitud.CuentaId == cuentaId, cancellationToken);
        if (cuenta is not { Activo: true } || propietario is null || propuesta is null || propuesta.Solicitud.RetiradaEl is not null || propuesta.Solicitud.CerradaEl is not null || propuesta.ReemplazadaEl is not null || propuesta.VenceEl <= ahora && propuesta.AceptadoEl is null || propuesta.AceptadoPor is not null && propuesta.AceptadoPor != usuarioId)
        {
            return null;
        }

        if (propuesta.AceptadoEl is null)
        {
            propuesta.AceptadoEl = ahora;
            propuesta.AceptadoPor = usuarioId;
            db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = propietario.UsuarioId, Accion = "suscripcion.plan-personalizado.aceptar", Entidad = nameof(PropuestaPlanPersonalizado), EntidadId = propuesta.IdPublico.ToString(), Fecha = ahora });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return propuesta;
    }

    /// <inheritdoc />
    public async Task<OrdenContratacion> CrearOrdenAsync(int cuentaId, Guid propuestaId, Guid usuarioId, Guid clave, DateTime ahora, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message052);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var propietario = await db.CuentasUsuarios.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.IdPublico == usuarioId && x.Usuario.Activo, cancellationToken);
        var propuesta = await db.Set<PropuestaPlanPersonalizado>().Include(x => x.Solicitud).FirstOrDefaultAsync(x => x.IdPublico == propuestaId && x.Solicitud.CuentaId == cuentaId, cancellationToken);
        if (cuenta is not { Activo: true } || propietario is null || propuesta is null || propuesta.Solicitud.RetiradaEl is not null || propuesta.AceptadoPor != usuarioId || propuesta.AceptadoEl is null || propuesta.ReemplazadaEl is not null)
        {
            return null;
        }

        var anterior = await db.Set<OrdenContratacion>().AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.ClaveIdempotencia == clave, cancellationToken);
        if (anterior is not null)
        {
            return anterior.PropuestaPersonalizadaId == propuesta.Id ? anterior : null;
        }

        var actual = await db.Suscripciones.AsNoTracking().Include(x => x.PeriodoContratado).Where(x => x.CuentaId == cuentaId && x.FechaInicio <= ahora).OrderByDescending(x => x.FechaInicio).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        var origen = actual?.PeriodoContratado;
        var desdePrueba = actual?.Estado == InvoiceSystemPE.Common.Enums.EstadoSuscripcion.Prueba;
        var alFinalizar = actual?.Estado == InvoiceSystemPE.Common.Enums.EstadoSuscripcion.Activa && origen is { BloqueadoPorPago: false } && origen.Inicio <= ahora && origen.Fin > ahora && actual.FechaInicio == origen.Inicio && actual.FechaFin == origen.Fin;
        if (propuesta.VenceEl <= ahora || propuesta.Precio < 0 || !desdePrueba && !alFinalizar
            || alFinalizar && await db.Suscripciones.AnyAsync(x => x.CuentaId == cuentaId && x.FechaInicio > origen.Inicio, cancellationToken))
        {
            return null;
        }

        var orden = new OrdenContratacion { CuentaId = cuentaId, PlanId = propuesta.PlanBaseId, PropuestaPersonalizadaId = propuesta.Id, CodigoPlan = propuesta.CodigoPlanBase, NombrePlan = propuesta.NombrePlanBase, Ciclo = propuesta.Ciclo.ToString(), Importe = propuesta.Precio, MaxEmpresas = propuesta.MaxEmpresas, MaxUsuarios = propuesta.MaxUsuarios, MaxComprobantesMes = propuesta.MaxComprobantes, PermiteApi = propuesta.PermiteApi, ClaveIdempotencia = clave, CreadoEl = ahora };
        if (alFinalizar)
        {
            orden.PeriodoOrigenId = origen.Id;
            orden.CambioAlFinalizar = true;
            orden.InicioPropuesto = origen.Fin;
            orden.FinPropuesto = propuesta.Ciclo == InvoiceSystemPE.Common.Enums.CicloFacturacion.Mensual ? origen.Fin.AddMonths(1) : origen.Fin.AddYears(1);
            orden.CreditoPropuesto = 0;
            orden.CostoPropuesto = propuesta.Precio;
            orden.PrecioPeriodoPropuesto = propuesta.Precio;
            orden.CotizacionVenceEl = propuesta.VenceEl < origen.Fin ? propuesta.VenceEl : origen.Fin;
            orden.CambioAceptadoPor = usuarioId;
            orden.CambioAceptadoEl = propuesta.AceptadoEl;
        }

        db.Add(orden);
        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = propietario.UsuarioId, Accion = "suscripcion.plan-personalizado.ordenar", Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Fecha = ahora });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return orden;
    }

    /// <inheritdoc />
    public async Task<OrdenContratacion> CrearOrdenInmediataAsync(SolicitudOrdenPersonalizadaInmediata solicitud, DateTime ahora, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message052);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {solicitud.CuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == solicitud.CuentaId, cancellationToken);
        var propietario = await db.CuentasUsuarios.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.CuentaId == solicitud.CuentaId && x.EsPropietario && x.Usuario.IdPublico == solicitud.UsuarioId && x.Usuario.Activo, cancellationToken);
        var propuesta = await db.Set<PropuestaPlanPersonalizado>().Include(x => x.Solicitud).FirstOrDefaultAsync(x => x.IdPublico == solicitud.PropuestaId && x.Solicitud.CuentaId == solicitud.CuentaId, cancellationToken);
        if (cuenta is not { Activo: true } || propietario is null || propuesta is null || propuesta.Solicitud.RetiradaEl is not null || propuesta.AceptadoPor != solicitud.UsuarioId || propuesta.AceptadoEl is null || propuesta.ReemplazadaEl is not null)
        {
            return null;
        }

        var anterior = await db.Set<OrdenContratacion>().AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == solicitud.CuentaId && x.ClaveIdempotencia == solicitud.Clave, cancellationToken);
        if (anterior is not null)
        {
            return anterior.PropuestaPersonalizadaId == propuesta.Id && anterior.CambioAlFinalizar == false && anterior.InicioPropuesto == solicitud.ConsultadoEl && anterior.FinPropuesto == solicitud.FinPeriodo && anterior.PrecioPeriodoPropuesto == solicitud.PrecioCiclo && anterior.CreditoPropuesto == solicitud.Credito && anterior.CostoPropuesto == solicitud.Costo && anterior.Importe == solicitud.Importe ? anterior : null;
        }

        var actual = await db.Suscripciones.AsNoTracking().Include(x => x.PeriodoContratado).Where(x => x.CuentaId == solicitud.CuentaId && x.FechaInicio <= ahora).OrderByDescending(x => x.FechaInicio).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        var origen = actual?.PeriodoContratado;
        var calculo = CalculoMejoraPersonalizada.Calcular(origen, propuesta, solicitud.ConsultadoEl);
        if (actual?.Estado != InvoiceSystemPE.Common.Enums.EstadoSuscripcion.Activa || origen is null || await new SuscripcionesRepository(db).CreditoObservadoAsync(solicitud.CuentaId, origen.Id, cancellationToken) || origen.Fin <= ahora || actual.FechaInicio != origen.Inicio || actual.FechaFin != origen.Fin
            || solicitud.ConsultadoEl > ahora || solicitud.ConsultadoEl < propuesta.AceptadoEl || solicitud.VenceEl <= ahora || propuesta.VenceEl <= ahora || solicitud.VenceEl > origen.Fin || solicitud.Importe < 0
            || solicitud.FinPeriodo != origen.Fin || solicitud.PrecioCiclo != propuesta.Precio || calculo is null || solicitud.Credito != calculo.Value.Credito || solicitud.Costo != calculo.Value.Costo || solicitud.Importe != solicitud.Costo - solicitud.Credito
            || await db.Suscripciones.AnyAsync(x => x.CuentaId == solicitud.CuentaId && x.FechaInicio > origen.Inicio, cancellationToken))
        {
            return null;
        }

        var orden = new OrdenContratacion { CuentaId = solicitud.CuentaId, PlanId = propuesta.PlanBaseId, PropuestaPersonalizadaId = propuesta.Id, CodigoPlan = propuesta.CodigoPlanBase, NombrePlan = propuesta.NombrePlanBase, Ciclo = propuesta.Ciclo.ToString(), Importe = solicitud.Importe, MaxEmpresas = propuesta.MaxEmpresas, MaxUsuarios = propuesta.MaxUsuarios, MaxComprobantesMes = propuesta.MaxComprobantes, PermiteApi = propuesta.PermiteApi, ClaveIdempotencia = solicitud.Clave, CreadoEl = ahora, PeriodoOrigenId = origen.Id, CambioAlFinalizar = false, InicioPropuesto = solicitud.ConsultadoEl, FinPropuesto = origen.Fin, CreditoPropuesto = solicitud.Credito, CostoPropuesto = solicitud.Costo, PrecioPeriodoPropuesto = propuesta.Precio, CotizacionVenceEl = solicitud.VenceEl < propuesta.VenceEl ? solicitud.VenceEl : propuesta.VenceEl, CambioAceptadoPor = solicitud.UsuarioId, CambioAceptadoEl = ahora };
        db.Add(orden);
        db.Auditorias.Add(new Auditoria { CuentaId = solicitud.CuentaId, UsuarioId = propietario.UsuarioId, Accion = "suscripcion.plan-personalizado.ordenar-inmediato", Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Fecha = ahora });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return orden;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SolicitudPlanPersonalizado>> ListarPlataformaAsync(long antesDe, int limite, CancellationToken cancellationToken = default)
    {
        return await db.Set<SolicitudPlanPersonalizado>().AsNoTracking().Include(x => x.Cuenta).Include(x => x.Propuestas.Where(p => p.ReemplazadaEl == null)).Where(x => antesDe == 0 || x.Id < antesDe).OrderByDescending(x => x.Id).Take(limite).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SolicitudPlanPersonalizado>> ListarAsync(int cuentaId, long antesDe, int limite, CancellationToken cancellationToken = default)
    {
        return await db.Set<SolicitudPlanPersonalizado>().AsNoTracking().Where(x => x.CuentaId == cuentaId && (antesDe == 0 || x.Id < antesDe)).OrderByDescending(x => x.Id).Take(limite).ToListAsync(cancellationToken);
    }
}