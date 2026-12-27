using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Conserva autorizaciones y revocaciones de renovación por cuenta.</summary>
public sealed class AutorizacionesRenovacionRepository(AppDbContext db) : IRepositorioAutorizacionesRenovacion
{
    /// <inheritdoc />
    public Task<AutorizacionRenovacion> VigenteAsync(int cuentaId, CancellationToken cancellationToken = default)
    {
        return db.Set<AutorizacionRenovacion>().AsNoTracking().Include(x => x.TarjetaPago).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.RevocadaEl == null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AutorizacionRenovacion> RegistrarAsync(int cuentaId, Guid tarjetaId, Guid usuarioId, string codigoPlan, string ciclo, decimal importe, string moneda, string version, DateTime ahora, byte[] texto, string huella, string url, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message026);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var propietario = await db.CuentasUsuarios.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.IdPublico == usuarioId && x.Usuario.Activo, cancellationToken);
        var tarjeta = await db.Set<TarjetaPago>().FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.IdPublico == tarjetaId && x.Estado == EstadoTarjetaPago.Activa && x.TarjetaProtegida != null, cancellationToken);
        var periodo = await db.Set<PeriodoContratado>().Include(x => x.Suscripcion).ThenInclude(x => x.Plan).Include(x => x.PropuestaPersonalizada).ThenInclude(x => x.Solicitud).Where(x => x.CuentaId == cuentaId && x.Inicio <= ahora && x.Fin > ahora && !x.BloqueadoPorPago && x.Suscripcion.Estado == EstadoSuscripcion.Activa).OrderByDescending(x => x.Inicio).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (cuenta is null || !cuenta.Activo || propietario is null || tarjeta is null || periodo is null || !periodo.Suscripcion.Plan.Activo || periodo.Suscripcion.Plan.Codigo != periodo.CodigoPlan || periodo.CodigoPlan != codigoPlan || periodo.Ciclo.ToString() != ciclo || periodo.Moneda != moneda || await db.Set<AutorizacionRenovacion>().AnyAsync(x => x.CuentaId == cuentaId && x.RevocadaEl == null, cancellationToken))
        {
            return null;
        }

        var precioPlan = periodo.Ciclo == CicloFacturacion.Mensual ? periodo.Suscripcion.Plan.PrecioMensual : periodo.Suscripcion.Plan.PrecioAnual;
        var precio = periodo.PropuestaPersonalizadaId is null ? precioPlan : CondicionesRenovacionPersonalizada.Precio(periodo, usuarioId);
        if (precio <= 0 || importe != precio)
        {
            return null;
        }

        var autorizacion = new AutorizacionRenovacion { CuentaId = cuentaId, TarjetaPagoId = tarjeta.Id, PeriodoContratadoId = periodo.Id, CodigoPlan = codigoPlan, Ciclo = periodo.Ciclo, ImporteMaximo = importe, Moneda = moneda, VersionCondiciones = version, TextoCondicionesUtf8 = texto, HuellaCondiciones = huella, UrlCondiciones = url, AceptadoPor = usuarioId, AceptadoEl = ahora, TarjetaPago = tarjeta };
        db.Add(autorizacion);
        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = propietario.UsuarioId, Accion = "suscripcion.renovacion.autorizar", Entidad = nameof(AutorizacionRenovacion), EntidadId = autorizacion.IdPublico.ToString(), Fecha = ahora });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return autorizacion;
    }

    /// <inheritdoc />
    public async Task<ResultadoRevocacionRenovacion> RevocarAsync(int cuentaId, Guid usuarioId, DateTime ahora, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message027);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        var propietario = await db.CuentasUsuarios.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.EsPropietario && x.Usuario.IdPublico == usuarioId && x.Usuario.Activo, cancellationToken);
        var autorizacion = await db.Set<AutorizacionRenovacion>().FirstOrDefaultAsync(x => x.CuentaId == cuentaId && x.RevocadaEl == null, cancellationToken);
        if (cuenta is null || propietario is null || autorizacion is null)
        {
            return new ResultadoRevocacionRenovacion(false, false);
        }

        var cargoPendiente = await db.Set<ReservaRenovacion>().AnyAsync(x => x.CuentaId == cuentaId && x.AutorizacionRenovacionId == autorizacion.Id && x.IntentoPagoId != null
            && (x.IntentoPago.Estado == EstadoIntentoPago.Preparando || x.IntentoPago.Estado == EstadoIntentoPago.Preparado || x.IntentoPago.Estado == EstadoIntentoPago.ResultadoDesconocido)
            && !db.Set<PagoVerificado>().Any(p => p.IntentoPagoId == x.IntentoPagoId && db.Set<PeriodoContratado>().Any(t => t.PagoVerificadoId == p.Id)), cancellationToken);
        autorizacion.RevocadaEl = ahora;
        autorizacion.RevocadaPor = usuarioId;
        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = propietario.UsuarioId, Accion = "suscripcion.renovacion.revocar", Entidad = nameof(AutorizacionRenovacion), EntidadId = autorizacion.IdPublico.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { cargoPendiente }), Fecha = ahora });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return new ResultadoRevocacionRenovacion(true, cargoPendiente);
    }
}