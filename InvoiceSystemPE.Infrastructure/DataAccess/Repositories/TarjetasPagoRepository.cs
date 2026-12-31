using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persiste reservas y referencias protegidas de tarjetas por cuenta.</summary>
public sealed class TarjetasPagoRepository(AppDbContext db) : IRepositorioTarjetasPago
{
    /// <inheritdoc />
    public async Task<(TarjetaPago Tarjeta, bool Creada)> ReservarAsync(TarjetaPago tarjeta, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message053);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {tarjeta.CuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == tarjeta.CuentaId, cancellationToken);
        if (cuenta is null || !cuenta.Activo)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message054);
        }

        var existente = await db.Set<TarjetaPago>().AsNoTracking().FirstOrDefaultAsync(x => x.CuentaId == tarjeta.CuentaId && x.ClaveIdempotencia == tarjeta.ClaveIdempotencia, cancellationToken);
        if (existente is not null)
        {
            return (existente, false);
        }

        db.Add(tarjeta);
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return (tarjeta, true);
    }

    /// <inheritdoc />
    public async Task<bool> GuardarClienteAsync(long id, string clienteProtegido, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational())
        {
            return await db.Set<TarjetaPago>().Where(x => x.Id == id && x.Estado == EstadoTarjetaPago.Preparando && x.ClienteProtegido == null)
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.ClienteProtegido, clienteProtegido), cancellationToken) == 1;
        }

        var tarjeta = await db.Set<TarjetaPago>().FirstOrDefaultAsync(x => x.Id == id && x.Estado == EstadoTarjetaPago.Preparando && x.ClienteProtegido == null, cancellationToken);
        if (tarjeta is null)
        {
            return false;
        }

        tarjeta.ClienteProtegido = clienteProtegido;
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ActivarAsync(long id, string tarjetaProtegida, string marca, string ultimosCuatro, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational())
        {
            return await db.Set<TarjetaPago>().Where(x => x.Id == id && x.Estado == EstadoTarjetaPago.Preparando && x.ClienteProtegido != null)
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.TarjetaProtegida, tarjetaProtegida).SetProperty(t => t.Marca, marca)
                    .SetProperty(t => t.UltimosCuatro, ultimosCuatro).SetProperty(t => t.Estado, EstadoTarjetaPago.Activa), cancellationToken) == 1;
        }

        var tarjeta = await db.Set<TarjetaPago>().FirstOrDefaultAsync(x => x.Id == id && x.Estado == EstadoTarjetaPago.Preparando && x.ClienteProtegido != null, cancellationToken);
        if (tarjeta is null)
        {
            return false;
        }

        tarjeta.TarjetaProtegida = tarjetaProtegida;
        tarjeta.Marca = marca;
        tarjeta.UltimosCuatro = ultimosCuatro;
        tarjeta.Estado = EstadoTarjetaPago.Activa;
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <inheritdoc />
    public async Task MarcarDesconocidaAsync(long id, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational())
        {
            await db.Set<TarjetaPago>().Where(x => x.Id == id && x.Estado == EstadoTarjetaPago.Preparando)
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.Estado, EstadoTarjetaPago.ResultadoDesconocido), cancellationToken);
            return;
        }

        var tarjeta = await db.Set<TarjetaPago>().FirstOrDefaultAsync(x => x.Id == id && x.Estado == EstadoTarjetaPago.Preparando, cancellationToken);
        if (tarjeta is not null)
        {
            tarjeta.Estado = EstadoTarjetaPago.ResultadoDesconocido;
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TarjetaPago>> ListarAsync(int cuentaId, CancellationToken cancellationToken = default)
    {
        return await db.Set<TarjetaPago>().AsNoTracking().Where(x => x.CuentaId == cuentaId).OrderByDescending(x => x.Id).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<TarjetaPago> ObtenerCondicionesAsync(int cuentaId, Guid tarjetaId, CancellationToken cancellationToken = default)
    {
        return db.Set<TarjetaPago>().AsNoTracking().Where(x => x.CuentaId == cuentaId && x.IdPublico == tarjetaId)
            .Select(x => new TarjetaPago { VersionCondiciones = x.VersionCondiciones, UrlCondiciones = x.UrlCondiciones, TextoCondicionesUtf8 = x.TextoCondicionesUtf8, HuellaCondiciones = x.HuellaCondiciones, AceptadoEl = x.AceptadoEl })
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> DeshabilitarAsync(int cuentaId, Guid tarjetaId, DateTime fecha, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message055);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var cuenta = db.Database.IsSqlServer()
            ? await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Cuentas.SingleOrDefaultAsync(x => x.Id == cuentaId, cancellationToken);
        if (cuenta is null || await db.Set<AutorizacionRenovacion>().AnyAsync(x => x.CuentaId == cuentaId && x.TarjetaPago.IdPublico == tarjetaId && x.RevocadaEl == null, cancellationToken))
        {
            return false;
        }

        var consulta = db.Set<TarjetaPago>().Where(x => x.CuentaId == cuentaId && x.IdPublico == tarjetaId && x.Estado == EstadoTarjetaPago.Activa);
        if (db.Database.IsRelational())
        {
            var actualizado = await consulta.ExecuteUpdateAsync(x => x.SetProperty(t => t.Estado, EstadoTarjetaPago.Retirada).SetProperty(t => t.RetiradaEl, fecha), cancellationToken) == 1;
            await transaccion.CommitAsync(cancellationToken);
            return actualizado;
        }

        var tarjeta = await consulta.FirstOrDefaultAsync(cancellationToken);
        if (tarjeta is null)
        {
            return false;
        }

        tarjeta.Estado = EstadoTarjetaPago.Retirada;
        tarjeta.RetiradaEl = fecha;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ReservarEliminacionAsync(int cuentaId, Guid tarjetaId, DateTime fecha, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<TarjetaPago>().Where(x => x.CuentaId == cuentaId && x.IdPublico == tarjetaId && x.Estado == EstadoTarjetaPago.Retirada && x.EliminacionSolicitadaEl == null && x.TarjetaProtegida != null);
        if (db.Database.IsRelational())
        {
            return await consulta.ExecuteUpdateAsync(x => x.SetProperty(t => t.EliminacionSolicitadaEl, fecha), cancellationToken) == 1;
        }

        var tarjeta = await consulta.FirstOrDefaultAsync(cancellationToken);
        if (tarjeta is null)
        {
            return false;
        }

        tarjeta.EliminacionSolicitadaEl = fecha;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ConfirmarEliminacionAsync(int cuentaId, Guid tarjetaId, DateTime fecha, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<TarjetaPago>().Where(x => x.CuentaId == cuentaId && x.IdPublico == tarjetaId && x.Estado == EstadoTarjetaPago.Retirada && x.EliminacionSolicitadaEl != null && x.EliminacionConfirmadaEl == null);
        if (db.Database.IsRelational())
        {
            return await consulta.ExecuteUpdateAsync(x => x.SetProperty(t => t.EliminacionConfirmadaEl, fecha).SetProperty(t => t.TarjetaProtegida, (string)null), cancellationToken) == 1;
        }

        var tarjeta = await consulta.FirstOrDefaultAsync(cancellationToken);
        if (tarjeta is null)
        {
            return false;
        }

        tarjeta.EliminacionConfirmadaEl = fecha;
        tarjeta.TarjetaProtegida = null;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public Task<TarjetaPago> ObtenerPendienteAsync(Guid tarjetaId, CancellationToken cancellationToken = default)
    {
        return db.Set<TarjetaPago>().AsNoTracking().FirstOrDefaultAsync(x => x.IdPublico == tarjetaId && x.Estado == EstadoTarjetaPago.ResultadoDesconocido && x.ClienteProtegido != null && x.TarjetaProtegida == null, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TarjetaPago> ObtenerEliminacionPendienteAsync(Guid tarjetaId, CancellationToken cancellationToken = default)
    {
        return db.Set<TarjetaPago>().AsNoTracking().FirstOrDefaultAsync(x => x.IdPublico == tarjetaId && x.Estado == EstadoTarjetaPago.Retirada && x.EliminacionSolicitadaEl != null && x.EliminacionConfirmadaEl == null && x.ClienteProtegido != null && x.TarjetaProtegida != null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ConciliarRegistroAsync(Guid tarjetaId, string clienteProtegido, string tarjetaProtegida, string marca, string ultimosCuatro, int operadorId, string motivo, DateTime fecha, CancellationToken cancellationToken = default)
    {
        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
        var consulta = db.Set<TarjetaPago>().Where(x => x.IdPublico == tarjetaId && x.Estado == EstadoTarjetaPago.ResultadoDesconocido && x.ClienteProtegido == clienteProtegido && x.TarjetaProtegida == null);
        var cuentaId = await consulta.Select(x => (int?)x.CuentaId).SingleOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return false;
        }

        if (db.Database.IsRelational())
        {
            var cambios = await consulta.ExecuteUpdateAsync(x => x.SetProperty(t => t.TarjetaProtegida, tarjetaProtegida).SetProperty(t => t.Marca, marca).SetProperty(t => t.UltimosCuatro, ultimosCuatro).SetProperty(t => t.Estado, EstadoTarjetaPago.Activa), cancellationToken);
            if (cambios != 1)
            {
                return false;
            }
        }
        else
        {
            var tarjeta = await consulta.SingleAsync(cancellationToken);
            tarjeta.TarjetaProtegida = tarjetaProtegida;
            tarjeta.Marca = marca;
            tarjeta.UltimosCuatro = ultimosCuatro;
            tarjeta.Estado = EstadoTarjetaPago.Activa;
        }

        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, UsuarioId = operadorId, Accion = "plataforma.tarjetas.conciliar-registro", Entidad = nameof(TarjetaPago), EntidadId = tarjetaId.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { motivo }), Fecha = fecha });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }
}