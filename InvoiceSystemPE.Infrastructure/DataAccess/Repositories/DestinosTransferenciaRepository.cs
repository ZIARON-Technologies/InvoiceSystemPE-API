using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persiste destinos de transferencia y auditorías de plataforma.</summary>
public sealed class DestinosTransferenciaRepository(AppDbContext db, IClienteActual cliente) : IRepositorioDestinosTransferencia
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<DestinoTransferencia>> ListarAsync(bool incluirInactivos, CancellationToken cancellationToken = default)
    {
        return await db.Set<DestinoTransferencia>().AsNoTracking().Include(x => x.EntidadFinanciera).Where(x => incluirInactivos || x.Activo && x.EntidadFinanciera.Activa).OrderBy(x => x.Entidad).ThenBy(x => x.Id).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> CrearAsync(DestinoTransferencia destino, Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AutorizadoAsync(auditoria, cancellationToken))
        {
            return false;
        }

        var nombreEntidad = await db.Set<EntidadFinanciera>().AsNoTracking().Where(x => x.Id == destino.EntidadFinancieraId && x.Activa).Select(x => x.Nombre).SingleOrDefaultAsync(cancellationToken);
        if (nombreEntidad is null)
        {
            return false;
        }

        destino.Entidad = nombreEntidad;
        auditoria.Ip = cliente.Ip is { Length: > 45 } ip ? ip[..45] : cliente.Ip;
        db.Add(destino);
        db.Auditorias.Add(auditoria);
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DesactivarAsync(Guid destinoId, Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AutorizadoAsync(auditoria, cancellationToken))
        {
            return false;
        }

        var consulta = db.Database.IsSqlServer()
            ? db.Set<DestinoTransferencia>().FromSqlInterpolated($"SELECT * FROM [DestinoTransferencia] WITH (UPDLOCK, HOLDLOCK) WHERE [IdPublico] = {destinoId}")
            : db.Set<DestinoTransferencia>().AsQueryable();
        var destino = await consulta.SingleOrDefaultAsync(x => x.IdPublico == destinoId && x.Activo, cancellationToken);
        if (destino is null)
        {
            return false;
        }

        destino.Activo = false;
        auditoria.Ip = cliente.Ip is { Length: > 45 } ip ? ip[..45] : cliente.Ip;
        db.Auditorias.Add(auditoria);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaccion is not null)
            {
                await transaccion.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }

        return true;
    }

    private Task<bool> AutorizadoAsync(Auditoria auditoria, CancellationToken cancellationToken)
    {
        return db.Set<PermisoPlataformaUsuario>().AnyAsync(x => x.UsuarioId == auditoria.UsuarioId && x.Usuario.Activo && x.Usuario.MfaHabilitado && x.Activo && x.Codigo == PermisosPlataforma.PagosConfigurar && (x.ExpiraEl == null || x.ExpiraEl > DateTime.UtcNow), cancellationToken);
    }
}