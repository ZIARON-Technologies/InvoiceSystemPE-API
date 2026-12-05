using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <inheritdoc />
public sealed class SeguridadCuentaRepository(AppDbContext db) : IRepositorioSeguridadCuenta
{
    /// <inheritdoc />
    public async Task<bool> ConsumirCodigoYDesafioAsync(DesafioMfa desafio, string hash, DateTime ahora, int maxIntentos, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsRelational())
        {
            var existe = await db.CodigosRecuperacionMfa.AnyAsync(x => x.UsuarioId == desafio.UsuarioId && x.HashCodigo == hash && x.UsadoEl == null && x.Usuario.Activo && x.Usuario.MfaHabilitado, cancellationToken);
            return existe && await ConsumirDesafioAsync(desafio, ahora, maxIntentos, cancellationToken)
                && await ConsumirCodigoRecuperacionAsync(desafio.UsuarioId, hash, ahora, cancellationToken);
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await ConsumirDesafioAsync(desafio, ahora, maxIntentos, cancellationToken)
            && await ConsumirCodigoRecuperacionAsync(desafio.UsuarioId, hash, ahora, cancellationToken))
        {
            await transaccion.CommitAsync(cancellationToken);
            return true;
        }

        await transaccion.RollbackAsync(cancellationToken);
        await db.Entry(desafio).ReloadAsync(cancellationToken);
        return false;
    }

    /// <inheritdoc />
    public async Task<bool> ConsumirDesafioAsync(DesafioMfa desafio, DateTime ahora, int maxIntentos, CancellationToken cancellationToken = default)
    {
        var consulta = db.DesafiosMfa.Where(x => x.Id == desafio.Id && x.ConsumidoEl == null && x.Expira > ahora && x.Intentos < maxIntentos && x.Usuario.Activo && x.Usuario.MfaHabilitado && (x.Usuario.BloqueadoHasta == null || x.Usuario.BloqueadoHasta <= ahora));
        if (db.Database.IsRelational())
        {
            var actualizado = await consulta.ExecuteUpdateAsync(x => x.SetProperty(d => d.ConsumidoEl, ahora), cancellationToken) == 1;
            await db.Entry(desafio).ReloadAsync(cancellationToken);
            return actualizado;
        }

        var vigente = await consulta.SingleOrDefaultAsync(cancellationToken);
        if (vigente is null)
        {
            return false;
        }

        vigente.ConsumidoEl = ahora;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> RegistrarFalloDesafioAsync(DesafioMfa desafio, DateTime ahora, int maxIntentos, CancellationToken cancellationToken = default)
    {
        var consulta = db.DesafiosMfa.Where(x => x.Id == desafio.Id && x.ConsumidoEl == null && x.Expira > ahora && x.Intentos < maxIntentos);
        if (db.Database.IsRelational())
        {
            var actualizado = await consulta.ExecuteUpdateAsync(x => x.SetProperty(d => d.Intentos, d => d.Intentos + 1)
                .SetProperty(d => d.ConsumidoEl, d => d.Intentos + 1 >= maxIntentos ? ahora : (DateTime?)null), cancellationToken) == 1;
            await db.Entry(desafio).ReloadAsync(cancellationToken);
            return actualizado;
        }

        var vigente = await consulta.SingleOrDefaultAsync(cancellationToken);
        if (vigente is null)
        {
            return false;
        }

        vigente.Intentos++;
        if (vigente.Intentos >= maxIntentos)
        {
            vigente.ConsumidoEl = ahora;
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> ConsumirCodigoRecuperacionAsync(int usuarioId, string hash, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var consulta = db.CodigosRecuperacionMfa.Where(x => x.UsuarioId == usuarioId && x.HashCodigo == hash && x.UsadoEl == null && x.Usuario.Activo && x.Usuario.MfaHabilitado);
        if (db.Database.IsRelational())
        {
            return await consulta.ExecuteUpdateAsync(x => x.SetProperty(c => c.UsadoEl, ahora), cancellationToken) == 1;
        }

        var codigo = await consulta.SingleOrDefaultAsync(cancellationToken);
        if (codigo is null)
        {
            return false;
        }

        codigo.UsadoEl = ahora;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public Task<DesafioMfa> ObtenerDesafioAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.DesafiosMfa.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.IdPublico == idPublico, cancellationToken);
    }

    /// <inheritdoc />
    public async Task InvalidarDesafiosAsync(int usuarioId, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var pendientes = await db.DesafiosMfa.Where(x => x.UsuarioId == usuarioId && x.ConsumidoEl == null).ToListAsync(cancellationToken);
        foreach (var desafio in pendientes)
        {
            desafio.ConsumidoEl = ahora;
        }
    }

    /// <inheritdoc />
    public async Task AgregarDesafioAsync(DesafioMfa desafio, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var anteriores = await db.DesafiosMfa
            .Where(x => x.UsuarioId == desafio.UsuarioId && (x.Expira <= ahora || x.ConsumidoEl != null))
            .ToListAsync(cancellationToken);
        db.DesafiosMfa.RemoveRange(anteriores);
        db.DesafiosMfa.Add(desafio);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CodigoRecuperacionMfa>> ObtenerCodigosRecuperacionDisponiblesAsync(int usuarioId, CancellationToken cancellationToken = default)
    {
        return await db.CodigosRecuperacionMfa.Where(x => x.UsuarioId == usuarioId && x.UsadoEl == null).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task ReemplazarCodigosRecuperacionAsync(int usuarioId, IEnumerable<string> hashes, CancellationToken cancellationToken = default)
    {
        await EliminarCodigosRecuperacionAsync(usuarioId, cancellationToken);
        db.CodigosRecuperacionMfa.AddRange(hashes.Select(hash => new CodigoRecuperacionMfa { UsuarioId = usuarioId, HashCodigo = hash }));
    }

    /// <inheritdoc />
    public async Task EliminarCodigosRecuperacionAsync(int usuarioId, CancellationToken cancellationToken = default)
    {
        db.CodigosRecuperacionMfa.RemoveRange(await db.CodigosRecuperacionMfa.Where(x => x.UsuarioId == usuarioId).ToListAsync(cancellationToken));
    }

    /// <inheritdoc />
    public Task<CodigoVerificacion> ObtenerCodigoVigenteAsync(int usuarioId, PropositoCodigoVerificacion proposito, DateTime ahora, CancellationToken cancellationToken = default)
    {
        return db.CodigosVerificacion
            .Where(x => x.UsuarioId == usuarioId && x.Proposito == proposito && x.ConsumidoEl == null && x.Expira > ahora)
            .OrderByDescending(x => x.CreadoEl)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task InvalidarCodigosAsync(int usuarioId, PropositoCodigoVerificacion proposito, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var vigentes = await db.CodigosVerificacion
            .Where(x => x.UsuarioId == usuarioId && x.Proposito == proposito && x.ConsumidoEl == null)
            .ToListAsync(cancellationToken);
        foreach (var codigo in vigentes)
        {
            codigo.ConsumidoEl = ahora;
        }
    }

    /// <inheritdoc />
    public void AgregarCodigo(CodigoVerificacion codigo)
    {
        db.CodigosVerificacion.Add(codigo);
    }
}