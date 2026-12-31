using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Indicadores operativos sin cargar datos de tarjetas ni evidencias.</summary>
public sealed class PanelPlataformaRepository(AppDbContext db) : IRepositorioPanelPlataforma
{
    /// <inheritdoc />
    public async Task<(bool Existe, IReadOnlyList<PagoCuentaPlataformaDetalle> Items, int Total)> ListarPagosCuentaAsync(Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        var existe = await db.Cuentas.AsNoTracking().AnyAsync(c => c.IdPublico == cuentaId, cancellationToken);
        if (!existe)
        {
            return (false, [], 0);
        }

        var consulta = db.Set<PagoVerificado>().AsNoTracking().Where(p => p.IntentoPago.Orden.Cuenta.IdPublico == cuentaId);
        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderByDescending(p => p.VerificadoEl).ThenByDescending(p => p.Id).Skip((numeroPagina - 1) * tamano).Take(tamano)
            .Select(p => new PagoCuentaPlataformaDetalle(p.IdPublico, p.IntentoPago.Orden.IdPublico, p.IntentoPago.Medio, p.Importe, p.Moneda, p.VerificadoEl, db.Set<PeriodoContratado>().Any(periodo => periodo.PagoVerificadoId == p.Id), p.CentimosDevueltos, p.DisputaDetectada, p.ReversionDetectada, p.RevisionRequerida)).ToListAsync(cancellationToken);

        return (true, items, total);
    }

    /// <inheritdoc />
    public async Task<(bool Existe, IReadOnlyList<PeriodoCuentaPlataformaDetalle> Items, int Total)> ListarPeriodosCuentaAsync(Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        var existe = await db.Cuentas.AsNoTracking().AnyAsync(c => c.IdPublico == cuentaId, cancellationToken);
        if (!existe)
        {
            return (false, [], 0);
        }

        var consulta = db.Set<PeriodoContratado>().AsNoTracking().Where(p => p.Cuenta.IdPublico == cuentaId);
        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderByDescending(p => p.Inicio).ThenByDescending(p => p.Id).Skip((numeroPagina - 1) * tamano).Take(tamano)
            .Select(p => new PeriodoCuentaPlataformaDetalle(p.CodigoPlan, p.NombrePlan, p.Ciclo, p.Importe, p.Moneda, p.Inicio, p.Fin, p.BloqueadoPorPago, p.MaxEmpresas, p.MaxUsuarios, p.MaxComprobantesMes, p.PermiteApi)).ToListAsync(cancellationToken);

        return (true, items, total);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<TarjetaPendienteDetalle> Items, int Total)> ListarTarjetasPendientesAsync(int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<TarjetaPago>().AsNoTracking().Where(x => x.Estado == EstadoTarjetaPago.Preparando || x.Estado == EstadoTarjetaPago.ResultadoDesconocido || x.EliminacionSolicitadaEl != null && x.EliminacionConfirmadaEl == null);
        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderBy(x => x.CreadoEl).ThenBy(x => x.Id).Skip((numeroPagina - 1) * tamano).Take(tamano)
            .Select(x => new TarjetaPendienteDetalle(x.IdPublico, x.Cuenta.IdPublico, x.Cuenta.Nombre, x.Estado, x.CreadoEl, x.EliminacionSolicitadaEl, x.ClienteProtegido != null, x.TarjetaProtegida != null)).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<IntentoPendienteDetalle> Items, int Total)> ListarIntentosPendientesAsync(int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<IntentoPago>().AsNoTracking().Where(x => x.Estado != EstadoIntentoPago.CerradoSinPago && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(periodo => periodo.PagoVerificadoId == p.Id)));
        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderBy(x => x.CreadoEl).ThenBy(x => x.Id).Skip((numeroPagina - 1) * tamano).Take(tamano)
            .Select(x => new IntentoPendienteDetalle(x.IdPublico, x.Orden.IdPublico, x.Orden.Cuenta.IdPublico, x.Orden.Cuenta.Nombre, x.Medio, x.Estado, x.Orden.Importe, x.CreadoEl, x.ExpiraEl, x.ReferenciaProveedor != null)).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<IncidenciaPagoDetalle> Items, int Total)> ListarIncidenciasAsync(int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<PagoVerificado>().AsNoTracking().Where(p => p.RevisionRequerida);
        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderByDescending(p => p.VerificadoEl).ThenByDescending(p => p.Id)
            .Skip((numeroPagina - 1) * tamano).Take(tamano)
            .Select(p => new IncidenciaPagoDetalle(p.IdPublico, p.IntentoPago.Orden.Cuenta.IdPublico, p.IntentoPago.Orden.Cuenta.Nombre, p.Importe, p.Moneda, p.CentimosDevueltos, p.DisputaDetectada, p.ReversionDetectada, p.VerificadoEl))
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<(IReadOnlyList<CuentaPlataformaDetalle> Items, int Total)> ListarCuentasAsync(string texto, EstadoCuentaPlataforma? estado, int? vencenEnDias, int numeroPagina, int tamano, DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var cuentas = db.Cuentas.AsNoTracking().Where(c => c.Activo);
        if (!string.IsNullOrEmpty(texto))
        {
            cuentas = cuentas.Where(c => c.Nombre.Contains(texto) || c.CorreoContacto.Contains(texto));
        }

        var consulta = cuentas.Select(c => new
        {
            c.Id,
            c.IdPublico,
            c.Nombre,
            c.CorreoContacto,
            EstadoSuscripcion = db.Suscripciones.Where(s => s.CuentaId == c.Id && s.FechaInicio <= ahoraUtc).OrderByDescending(s => s.FechaInicio).ThenByDescending(s => s.Id).Select(s => (EstadoSuscripcion?)s.Estado).FirstOrDefault(),
            Bloqueado = db.Suscripciones.Where(s => s.CuentaId == c.Id && s.FechaInicio <= ahoraUtc).OrderByDescending(s => s.FechaInicio).ThenByDescending(s => s.Id).Select(s => s.PeriodoContratado != null && s.PeriodoContratado.BloqueadoPorPago).FirstOrDefault(),
            VenceEl = db.Suscripciones.Where(s => s.CuentaId == c.Id && s.FechaInicio <= ahoraUtc).OrderByDescending(s => s.FechaInicio).ThenByDescending(s => s.Id).Select(s => s.Estado == EstadoSuscripcion.Prueba ? s.FinPrueba : s.FechaFin).FirstOrDefault(),
            CodigoPlan = db.Suscripciones.Where(s => s.CuentaId == c.Id && s.FechaInicio <= ahoraUtc).OrderByDescending(s => s.FechaInicio).ThenByDescending(s => s.Id).Select(s => s.PeriodoContratado != null ? s.PeriodoContratado.CodigoPlan : s.Plan.Codigo).FirstOrDefault(),
            NombrePlan = db.Suscripciones.Where(s => s.CuentaId == c.Id && s.FechaInicio <= ahoraUtc).OrderByDescending(s => s.FechaInicio).ThenByDescending(s => s.Id).Select(s => s.PeriodoContratado != null ? s.PeriodoContratado.NombrePlan : s.Plan.Nombre).FirstOrDefault(),
            Vouchers = db.Set<VoucherTransferencia>().Count(v => v.CuentaId == c.Id && v.PendienteRevision)
        }).Select(x => new
        {
            x.Id,
            x.IdPublico,
            x.Nombre,
            x.CorreoContacto,
            x.CodigoPlan,
            x.NombrePlan,
            x.VenceEl,
            x.Vouchers,
            Estado = x.EstadoSuscripcion == null ? EstadoCuentaPlataforma.SinSuscripcion
                : x.Bloqueado || x.EstadoSuscripcion == EstadoSuscripcion.Suspendida ? EstadoCuentaPlataforma.Suspendida
                : x.EstadoSuscripcion == EstadoSuscripcion.Cancelada ? EstadoCuentaPlataforma.Cancelada
                : x.EstadoSuscripcion == EstadoSuscripcion.Vencida || x.EstadoSuscripcion == EstadoSuscripcion.Prueba && x.VenceEl == null || x.VenceEl != null && x.VenceEl <= ahoraUtc ? EstadoCuentaPlataforma.Vencida
                : x.EstadoSuscripcion == EstadoSuscripcion.Prueba ? EstadoCuentaPlataforma.Prueba
                : x.EstadoSuscripcion == EstadoSuscripcion.Activa ? EstadoCuentaPlataforma.Activa
                : EstadoCuentaPlataforma.Desconocida
        });

        if (estado is not null)
        {
            consulta = consulta.Where(x => x.Estado == estado.Value);
        }

        if (vencenEnDias is not null)
        {
            var limite = ahoraUtc.AddDays(vencenEnDias.Value);
            consulta = consulta.Where(x => (x.Estado == EstadoCuentaPlataforma.Prueba || x.Estado == EstadoCuentaPlataforma.Activa) && x.VenceEl != null && x.VenceEl > ahoraUtc && x.VenceEl <= limite);
        }

        var total = await consulta.CountAsync(cancellationToken);
        var pagina = await consulta.OrderBy(x => x.Nombre).ThenBy(x => x.Id).Skip((numeroPagina - 1) * tamano).Take(tamano).ToListAsync(cancellationToken);
        var items = pagina.Select(x => new CuentaPlataformaDetalle(x.IdPublico, x.Nombre, x.CorreoContacto, x.Estado, x.CodigoPlan, x.NombrePlan, x.VenceEl, x.Vouchers)).ToList();

        return (items, total);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ResumenPlataforma> ObtenerAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var cuentas = db.Cuentas.AsNoTracking().Where(c => c.Activo).Select(c => new
        {
            Estado = db.Suscripciones.Where(s => s.CuentaId == c.Id && s.FechaInicio <= ahoraUtc).OrderByDescending(s => s.FechaInicio).ThenByDescending(s => s.Id).Select(s => (EstadoSuscripcion?)s.Estado).FirstOrDefault(),
            FinPrueba = db.Suscripciones.Where(s => s.CuentaId == c.Id && s.FechaInicio <= ahoraUtc).OrderByDescending(s => s.FechaInicio).ThenByDescending(s => s.Id).Select(s => s.FinPrueba).FirstOrDefault(),
            FechaFin = db.Suscripciones.Where(s => s.CuentaId == c.Id && s.FechaInicio <= ahoraUtc).OrderByDescending(s => s.FechaInicio).ThenByDescending(s => s.Id).Select(s => s.FechaFin).FirstOrDefault(),
            Bloqueado = db.Suscripciones.Where(s => s.CuentaId == c.Id && s.FechaInicio <= ahoraUtc).OrderByDescending(s => s.FechaInicio).ThenByDescending(s => s.Id).Select(s => s.PeriodoContratado != null && s.PeriodoContratado.BloqueadoPorPago).FirstOrDefault()
        });
        var total = await cuentas.CountAsync(cancellationToken);
        var prueba = await cuentas.CountAsync(c => !c.Bloqueado && c.Estado == EstadoSuscripcion.Prueba && c.FinPrueba != null && c.FinPrueba > ahoraUtc, cancellationToken);
        var activos = await cuentas.CountAsync(c => !c.Bloqueado && c.Estado == EstadoSuscripcion.Activa && (c.FechaFin == null || c.FechaFin > ahoraUtc), cancellationToken);
        var vencidas = await cuentas.CountAsync(c => !c.Bloqueado && (c.Estado == EstadoSuscripcion.Vencida || c.Estado == EstadoSuscripcion.Prueba && (c.FinPrueba == null || c.FinPrueba <= ahoraUtc) || c.Estado == EstadoSuscripcion.Activa && c.FechaFin != null && c.FechaFin <= ahoraUtc), cancellationToken);
        var canceladas = await cuentas.CountAsync(c => !c.Bloqueado && c.Estado == EstadoSuscripcion.Cancelada, cancellationToken);
        var suspendidas = await cuentas.CountAsync(c => c.Bloqueado || c.Estado == EstadoSuscripcion.Suspendida, cancellationToken);
        var sinSuscripcion = await cuentas.CountAsync(c => c.Estado == null, cancellationToken);
        var vouchers = await db.Set<VoucherTransferencia>().CountAsync(x => x.PendienteRevision, cancellationToken);
        var sinAplicar = await db.Set<IntentoPago>().CountAsync(x => !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.Id && db.Set<PeriodoContratado>().Any(periodo => periodo.PagoVerificadoId == p.Id)), cancellationToken);
        var ambiguos = await db.Set<IntentoPago>().CountAsync(x => x.Estado == EstadoIntentoPago.ResultadoDesconocido, cancellationToken);
        var inicioMes = new DateTime(ahoraUtc.Year, ahoraUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var finMes = inicioMes.AddMonths(1);
        var periodos = db.Set<PeriodoContratado>().Where(x => x.Inicio >= inicioMes && x.Inicio < finMes && x.Inicio <= ahoraUtc && x.Moneda == "PEN");
        var cantidadPeriodos = await periodos.CountAsync(cancellationToken);
        var importePeriodos = await periodos.SumAsync(x => (decimal?)x.Importe, cancellationToken) ?? 0;

        return new ResumenPlataforma(ahoraUtc, total, prueba, activos, vencidas, canceladas, suspendidas, sinSuscripcion, vouchers, sinAplicar, ambiguos, cantidadPeriodos, importePeriodos);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TendenciaMensualPlataforma>> TendenciasAsync(int meses, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        var ahoraPeru = ahoraUtc + HoraPeru.DiferenciaUtc;
        var primerMes = new DateTime(ahoraPeru.Year, ahoraPeru.Month, 1, 0, 0, 0, DateTimeKind.Unspecified).AddMonths(1 - meses);
        var desdeUtc = DateTime.SpecifyKind(primerMes - HoraPeru.DiferenciaUtc, DateTimeKind.Utc);

        var cuentasNuevas = await db.Cuentas.AsNoTracking().Where(c => c.CreadoEl >= desdeUtc && c.CreadoEl <= ahoraUtc).Select(c => c.CreadoEl).ToListAsync(cancellationToken);
        var periodos = db.Set<PeriodoContratado>().AsNoTracking();
        var porCuenta = await periodos.GroupBy(p => p.CuentaId)
            .Select(g => new { Primero = g.Min(p => p.Inicio), Ultimo = g.Max(p => p.Fin) })
            .Where(x => x.Primero >= desdeUtc || x.Ultimo >= desdeUtc)
            .ToListAsync(cancellationToken);
        var aplicados = await periodos.Where(p => p.Moneda == "PEN" && p.Inicio >= desdeUtc && p.Inicio <= ahoraUtc).Select(p => new { p.Inicio, p.Importe }).ToListAsync(cancellationToken);
        var pagos = await db.Set<PagoVerificado>().AsNoTracking().Where(p => p.Moneda == "PEN" && p.VerificadoEl >= desdeUtc && p.VerificadoEl <= ahoraUtc)
            .Select(p => new { p.VerificadoEl, p.Importe, p.CentimosDevueltos }).ToListAsync(cancellationToken);

        // Mes de Perú (año * 12 + mes) de una fecha UTC.
        static int MesPeru(DateTime utc)
        {
            var fecha = utc + HoraPeru.DiferenciaUtc;
            return fecha.Year * 12 + fecha.Month;
        }

        var resultado = new List<TendenciaMensualPlataforma>(meses);
        for (var i = 0; i < meses; i++)
        {
            var mes = primerMes.AddMonths(i);
            var clave = mes.Year * 12 + mes.Month;
            var periodosMes = aplicados.Where(p => MesPeru(p.Inicio) == clave).ToList();
            resultado.Add(new TendenciaMensualPlataforma(mes.Year, mes.Month,
                cuentasNuevas.Count(c => MesPeru(c) == clave),
                porCuenta.Count(c => c.Primero <= ahoraUtc && MesPeru(c.Primero) == clave),
                porCuenta.Count(c => c.Ultimo <= ahoraUtc && MesPeru(c.Ultimo) == clave),
                periodosMes.Count,
                periodosMes.Sum(p => p.Importe),
                pagos.Where(p => MesPeru(p.VerificadoEl) == clave).Sum(p => p.Importe - p.CentimosDevueltos / 100m)));
        }

        return resultado;
    }
}