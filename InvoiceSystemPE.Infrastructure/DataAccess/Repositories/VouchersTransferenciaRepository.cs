using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Serializa la recepción de vouchers frente a otros pagos de la misma cuenta.</summary>
public sealed class VouchersTransferenciaRepository(AppDbContext db, IAlmacenamientoArchivos almacenamiento, IClienteActual cliente = null) : IRepositorioVouchersTransferencia
{
    /// <inheritdoc />
    public Task<int?> ObtenerDestinoAsync(Guid destinoId, CancellationToken cancellationToken = default)
    {
        return db.Set<DestinoTransferencia>().AsNoTracking().Where(x => x.IdPublico == destinoId).Select(x => (int?)x.Id).SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ResultadoResolucionVoucher> ResolverAsync(Guid idPublico, Guid operadorId, bool aprobar, string motivo, int? entidadFinancieraId, string hashReferencia, decimal? importeConfirmado, DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("La resolución de vouchers requiere SQL Server.");
        }

        var cuentaId = await db.Set<VoucherTransferencia>().AsNoTracking().Where(x => x.IdPublico == idPublico).Select(x => (int?)x.CuentaId).SingleOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return ResultadoResolucionVoucher.NoEncontrado;
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var voucher = await db.Set<VoucherTransferencia>().Include(x => x.DestinoTransferencia).Include(x => x.Orden).ThenInclude(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud).SingleOrDefaultAsync(x => x.IdPublico == idPublico && x.CuentaId == cuentaId, cancellationToken);
        var operador = await db.Usuarios.SingleOrDefaultAsync(x => x.IdPublico == operadorId && x.Activo && x.MfaHabilitado, cancellationToken);
        var autorizado = operador is not null && await db.Set<PermisoPlataformaUsuario>().AnyAsync(x => x.UsuarioId == operador.Id && x.Usuario.Activo && x.Usuario.MfaHabilitado && x.Activo && x.Codigo == PermisosPlataforma.PagosResolver && (x.ExpiraEl == null || x.ExpiraEl > DateTime.UtcNow), cancellationToken);
        if (cuenta is null || !cuenta.Activo || voucher is null || !voucher.PendienteRevision || !autorizado || voucher.EnviadoPor == operadorId || voucher.Orden.CuentaId != cuentaId)
        {
            return ResultadoResolucionVoucher.Conflicto;
        }

        if (aprobar)
        {
            var orden = voucher.Orden;
            var redencion = await db.Set<RedencionCupon>().SingleOrDefaultAsync(x => x.OrdenId == orden.Id, cancellationToken);
            if (redencion is not null && (orden.PeriodoOrigenId is not null || redencion.CuentaId != cuentaId || redencion.Estado != EstadoRedencionCupon.Reservada || redencion.ReservaVenceEl is null || voucher.CreadoEl >= redencion.ReservaVenceEl))
            {
                return ResultadoResolucionVoucher.Conflicto;
            }

            var actual = await db.Suscripciones.Where(x => x.CuentaId == cuentaId && x.FechaInicio <= ahoraUtc).OrderByDescending(x => x.FechaInicio).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
            if (orden.PropuestaPersonalizadaId is not null && (!ValidadorOrdenPersonalizada.Coincide(orden, voucher.EnviadoPor, voucher.CreadoEl) || redencion is not null)
                || actual is null || importeConfirmado != orden.Importe || orden.Importe <= 0 || string.IsNullOrEmpty(hashReferencia) || entidadFinancieraId is null
                || voucher.DestinoTransferencia?.EntidadFinancieraId != entidadFinancieraId || !await db.Set<EntidadFinanciera>().AnyAsync(x => x.Id == entidadFinancieraId, cancellationToken)
                || !Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var ciclo) || !Enum.IsDefined(ciclo)
                || await db.Set<VoucherTransferencia>().AnyAsync(x => x.HashReferenciaBancaria == hashReferencia, cancellationToken))
            {
                return ResultadoResolucionVoucher.Conflicto;
            }

            DateTime inicio;
            DateTime fin;
            if (orden.PeriodoOrigenId is null)
            {
                if (actual.Estado != EstadoSuscripcion.Prueba || await db.Suscripciones.AnyAsync(x => x.CuentaId == cuentaId && x.Estado == EstadoSuscripcion.Activa && (x.FechaFin == null || x.FechaFin > ahoraUtc), cancellationToken))
                {
                    return ResultadoResolucionVoucher.Conflicto;
                }

                inicio = ahoraUtc;
                fin = ciclo == CicloFacturacion.Mensual ? inicio.AddMonths(1) : inicio.AddYears(1);
            }
            else
            {
                var origen = await db.Set<PeriodoContratado>().Include(x => x.Suscripcion).FirstOrDefaultAsync(x => x.Id == orden.PeriodoOrigenId && x.CuentaId == cuentaId, cancellationToken);
                if (origen is null || origen.BloqueadoPorPago || origen.Suscripcion.Estado != EstadoSuscripcion.Activa
                    || orden.PropuestaPersonalizadaId is not null && !ValidadorOrdenPersonalizada.CoincideConPeriodo(orden, origen)
                    || origen.Suscripcion.FechaInicio != origen.Inicio || origen.Suscripcion.FechaFin != origen.Fin
                    || orden.CambioAceptadoPor != voucher.EnviadoPor || orden.CambioAceptadoEl is null || orden.CotizacionVenceEl is null
                    || orden.CambioAceptadoEl > voucher.CreadoEl || voucher.CreadoEl >= orden.CotizacionVenceEl
                    || orden.CambioAlFinalizar is null || orden.InicioPropuesto is null || orden.FinPropuesto is null
                    || orden.InicioPropuesto >= orden.FinPropuesto || await db.Suscripciones.AnyAsync(x => x.CuentaId == cuentaId && x.FechaInicio > origen.Inicio, cancellationToken))
                {
                    return ResultadoResolucionVoucher.Conflicto;
                }

                if (orden.CambioAlFinalizar == false && await new SuscripcionesRepository(db).CreditoObservadoAsync(cuentaId.Value, origen.Id, cancellationToken))
                {
                    return ResultadoResolucionVoucher.Conflicto;
                }

                inicio = orden.InicioPropuesto.Value;
                fin = orden.FinPropuesto.Value;
                if (orden.CambioAlFinalizar == true ? inicio != origen.Fin || ahoraUtc > inicio : inicio < origen.Inicio || inicio > ahoraUtc || inicio >= origen.Fin || fin != origen.Fin || ahoraUtc >= fin)
                {
                    return ResultadoResolucionVoucher.Conflicto;
                }

                if (orden.CambioAlFinalizar == false)
                {
                    origen.Suscripcion.FechaFin = inicio;
                }
            }

            var suscripcion = new Suscripcion { CuentaId = cuentaId.Value, PlanId = orden.PlanId, Estado = EstadoSuscripcion.Activa, FechaInicio = inicio, FechaFin = fin };
            db.Set<PeriodoContratado>().Add(new PeriodoContratado { CuentaId = cuentaId.Value, PropuestaPersonalizadaId = orden.PropuestaPersonalizadaId, VoucherTransferenciaId = voucher.Id, Suscripcion = suscripcion, CodigoPlan = orden.CodigoPlan, NombrePlan = orden.NombrePlan, Ciclo = ciclo, Importe = orden.Importe, ValorParaCredito = orden.CambioAlFinalizar == true ? orden.Importe : orden.CostoPropuesto ?? orden.Importe, PrecioReferenciaCiclo = orden.PrecioPeriodoPropuesto ?? orden.Importe + (redencion?.Descuento ?? 0), Moneda = "PEN", MaxEmpresas = orden.MaxEmpresas, MaxUsuarios = orden.MaxUsuarios, MaxComprobantesMes = orden.MaxComprobantesMes, PermiteApi = orden.PermiteApi, Inicio = inicio, Fin = fin });
            voucher.HashReferenciaBancaria = hashReferencia;
            voucher.EntidadFinancieraId = entidadFinancieraId;
            if (redencion is not null)
            {
                redencion.Estado = EstadoRedencionCupon.Aplicada;
                db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = operador.Id, Accion = "suscripcion.cupon.aplicar", Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Fecha = ahoraUtc });
            }
        }

        voucher.PendienteRevision = false;
        voucher.Aprobado = aprobar;
        voucher.ResueltoPor = operadorId;
        voucher.ResueltoEl = ahoraUtc;
        voucher.MotivoResolucion = motivo;
        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = operador.Id, Accion = aprobar ? "plataforma.vouchers.aprobar" : "plataforma.vouchers.rechazar", Entidad = nameof(VoucherTransferencia), EntidadId = idPublico.ToString(), Fecha = ahoraUtc, Ip = cliente?.Ip is { Length: > 45 } ip ? ip[..45] : cliente?.Ip });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaccion is not null)
            {
                await transaccion.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            return ResultadoResolucionVoucher.Conflicto;
        }

        return ResultadoResolucionVoucher.Resuelto;
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<VoucherTransferencia> Items, int Total)> ListarResueltosAsync(Guid? cuentaId, bool? aprobado, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<VoucherTransferencia>().AsNoTracking().Where(x => !x.PendienteRevision && x.Aprobado != null);
        if (cuentaId is not null)
        {
            consulta = consulta.Where(x => x.Cuenta.IdPublico == cuentaId.Value);
        }

        if (aprobado is not null)
        {
            consulta = consulta.Where(x => x.Aprobado == aprobado.Value);
        }

        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.Include(x => x.Cuenta).Include(x => x.Orden).Include(x => x.DestinoTransferencia).ThenInclude(x => x.EntidadFinanciera).OrderByDescending(x => x.ResueltoEl).ThenByDescending(x => x.Id)
            .Skip((numeroPagina - 1) * tamano).Take(tamano).ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<VoucherTransferencia> Items, int Total)> ListarPendientesAsync(int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<VoucherTransferencia>().AsNoTracking().Where(x => x.PendienteRevision);
        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.Include(x => x.Cuenta).Include(x => x.Orden).Include(x => x.DestinoTransferencia).ThenInclude(x => x.EntidadFinanciera).OrderBy(x => x.CreadoEl).ThenBy(x => x.Id).Skip((numeroPagina - 1) * tamano).Take(tamano).ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <inheritdoc />
    public Task<VoucherTransferencia> ObtenerPendienteAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Set<VoucherTransferencia>().AsNoTracking().Include(x => x.DestinoTransferencia).FirstOrDefaultAsync(x => x.IdPublico == idPublico && x.PendienteRevision, cancellationToken);
    }

    /// <inheritdoc />
    public Task<VoucherTransferencia> ObtenerAsync(int cuentaId, long ordenId, CancellationToken cancellationToken = default)
    {
        return db.Set<VoucherTransferencia>().AsNoTracking().Include(x => x.DestinoTransferencia).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.OrdenContratacionId == ordenId, cancellationToken);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<VoucherTransferencia> RegistrarAsync(VoucherTransferencia voucher, byte[] contenido, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("La recepción de vouchers requiere SQL Server.");
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSqlInterpolated($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {voucher.CuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == voucher.CuentaId, cancellationToken);
        var orden = await db.Set<OrdenContratacion>().AsNoTracking().Include(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud).FirstOrDefaultAsync(x => x.Id == voucher.OrdenContratacionId && x.CuentaId == voucher.CuentaId, cancellationToken);
        var propietarioVigente = await db.CuentasUsuarios.AnyAsync(x => x.CuentaId == voucher.CuentaId && x.EsPropietario && x.Usuario.Activo && x.Usuario.IdPublico == voucher.EnviadoPor, cancellationToken);
        if (cuenta is null || !cuenta.Activo || orden is null || !propietarioVigente)
        {
            return null;
        }

        var redencion = await db.Set<RedencionCupon>().AsNoTracking().FirstOrDefaultAsync(x => x.OrdenId == orden.Id && x.CuentaId == voucher.CuentaId, cancellationToken);
        CuponPromocional cupon = null;
        if (redencion is not null)
        {
            cupon = db.Database.IsSqlServer()
                ? await db.Set<CuponPromocional>().FromSqlInterpolated($"SELECT * FROM [CuponPromocional] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {redencion.CuponId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
                : await db.Set<CuponPromocional>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == redencion.CuponId, cancellationToken);
        }

        var existente = await ObtenerAsync(voucher.CuentaId, voucher.OrdenContratacionId, cancellationToken);
        if (existente is not null)
        {
            return existente.HashSha256 == voucher.HashSha256 && existente.DestinoTransferenciaId == voucher.DestinoTransferenciaId ? existente : null;
        }

        var destinoId = voucher.DestinoTransferenciaId;
        var destinoExiste = destinoId > 0 && (db.Database.IsSqlServer()
            ? await db.Set<DestinoTransferencia>().FromSqlInterpolated($"SELECT * FROM [DestinoTransferencia] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {destinoId}").AnyAsync(cancellationToken)
            : await db.Set<DestinoTransferencia>().AnyAsync(x => x.Id == destinoId, cancellationToken));
        if (!destinoExiste)
        {
            return null;
        }

        var actual = await db.Suscripciones.AsNoTracking().Include(x => x.PeriodoContratado).Where(x => x.CuentaId == voucher.CuentaId).OrderByDescending(x => x.FechaInicio).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        var transferenciaPendiente = await db.Set<VoucherTransferencia>().AnyAsync(x => x.CuentaId == voucher.CuentaId && x.PendienteRevision, cancellationToken);
        var pagoPendiente = await db.Set<IntentoPago>().AnyAsync(x => x.Estado != EstadoIntentoPago.CerradoSinPago && x.Orden.CuentaId == voucher.CuentaId && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(periodo => periodo.PagoVerificadoId == p.Id)), cancellationToken);
        if (orden.CambioAlFinalizar == false && orden.PeriodoOrigenId is { } origenId && await new SuscripcionesRepository(db).CreditoObservadoAsync(voucher.CuentaId, origenId, cancellationToken))
        {
            return null;
        }

        var ahora = DateTime.UtcNow;
        var plan = await db.Planes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == orden.PlanId && x.Activo, cancellationToken);
        var precio = orden.Ciclo == CicloFacturacion.Mensual.ToString() ? plan?.PrecioMensual : plan?.PrecioAnual;
        var planInicialValido = orden.PeriodoOrigenId is not null || orden.PropuestaPersonalizadaId is not null || redencion is not null
            || Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var cicloInicial) && Enum.IsDefined(cicloInicial) && plan is not null && precio == orden.Importe && plan.Codigo == orden.CodigoPlan;
        var cambioValido = orden.PeriodoOrigenId is not null && orden.CambioAceptadoPor == voucher.EnviadoPor && orden.CambioAceptadoEl is not null
            && orden.CambioAceptadoEl <= ahora && orden.CotizacionVenceEl > ahora && actual?.Estado == EstadoSuscripcion.Activa
            && actual.PeriodoContratado is { BloqueadoPorPago: false } periodo && periodo.Id == orden.PeriodoOrigenId
            && actual.FechaInicio == periodo.Inicio && actual.FechaFin == periodo.Fin && periodo.Fin > ahora
            && (orden.PropuestaPersonalizadaId is not null ? ValidadorOrdenPersonalizada.Coincide(orden, voucher.EnviadoPor, ahora) && ValidadorOrdenPersonalizada.CoincideConPeriodo(orden, periodo)
                : plan is not null && plan.Codigo == orden.CodigoPlan && plan.Nombre == orden.NombrePlan && precio == orden.PrecioPeriodoPropuesto
                    && plan.MaxEmpresas == orden.MaxEmpresas && plan.MaxUsuarios == orden.MaxUsuarios && plan.MaxComprobantesMes == orden.MaxComprobantesMes && plan.PermiteApi == orden.PermiteApi);
        var promocionValida = redencion is null || orden.PeriodoOrigenId is null && redencion.Estado == EstadoRedencionCupon.Reservada
            && redencion.ReservaVenceEl > ahora && cupon is { Activo: true }
            && (cupon.CuentaId == null || cupon.CuentaId == voucher.CuentaId) && (cupon.PlanId == null || cupon.PlanId == orden.PlanId)
            && plan is not null && precio == orden.Importe + redencion.Descuento && plan.Codigo == orden.CodigoPlan
            && plan.MaxEmpresas == orden.MaxEmpresas && plan.MaxUsuarios == orden.MaxUsuarios && plan.MaxComprobantesMes == orden.MaxComprobantesMes && plan.PermiteApi == orden.PermiteApi;
        if (orden.PropuestaPersonalizadaId is not null && (!ValidadorOrdenPersonalizada.Coincide(orden, voucher.EnviadoPor, ahora) || redencion is not null)
            || !planInicialValido || !promocionValida || actual is null || (orden.PeriodoOrigenId is null ? actual.Estado != EstadoSuscripcion.Prueba : !cambioValido) || transferenciaPendiente || pagoPendiente)
        {
            return null;
        }

        // El nombre es aleatorio y privado; si la base falla después de guardar, el archivo queda huérfano para limpieza operativa.
        voucher.CreadoEl = ahora;
        await almacenamiento.GuardarAsync(voucher.Ruta, contenido, cancellationToken);
        db.Set<VoucherTransferencia>().Add(voucher);
        var remitente = await db.Usuarios.Where(x => x.IdPublico == voucher.EnviadoPor).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        db.Auditorias.Add(new Auditoria { CuentaId = voucher.CuentaId, UsuarioId = remitente, Accion = AccionesAuditoria.VoucherRegistrado, Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Fecha = ahora, Ip = cliente?.Ip is { Length: > 45 } ip ? ip[..45] : cliente?.Ip });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return voucher;
    }
}