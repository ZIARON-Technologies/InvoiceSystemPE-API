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
    public Task<DesafioMfa> ObtenerDesafioAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.DesafiosMfa.Include(x => x.Usuario).FirstOrDefaultAsync(x => x.IdPublico == idPublico, cancellationToken);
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