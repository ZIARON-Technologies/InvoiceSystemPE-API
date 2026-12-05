using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persistencia del catálogo financiero y su auditoría.</summary>
public sealed class EntidadesFinancierasRepository(AppDbContext db, IClienteActual cliente) : IRepositorioEntidadesFinancieras
{
    /// <inheritdoc />
    public Task<EntidadFinanciera> ObtenerActivaAsync(string codigo, CancellationToken cancellationToken = default)
    {
        return db.Set<EntidadFinanciera>().AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == codigo && x.Activa, cancellationToken);
    }

    /// <inheritdoc />
    public Task<EntidadFinanciera> ObtenerPorCodigoAsync(string codigo, CancellationToken cancellationToken = default)
    {
        return db.Set<EntidadFinanciera>().AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == codigo, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EntidadFinanciera>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return await db.Set<EntidadFinanciera>().AsNoTracking().OrderBy(x => x.Nombre).ThenBy(x => x.Id).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> CrearAsync(EntidadFinanciera entidad, Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AutorizadoAsync(auditoria, cancellationToken))
        {
            return false;
        }

        db.Set<EntidadFinanciera>().Add(entidad);
        auditoria.Detalle = System.Text.Json.JsonSerializer.Serialize(new { entidad.Codigo, entidad.Nombre, entidad.Activa });
        auditoria.Ip = cliente.Ip is { Length: > 45 } ip ? ip[..45] : cliente.Ip;
        db.Auditorias.Add(auditoria);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaccion is not null)
            {
                await transaccion.CommitAsync(cancellationToken);
            }

            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<bool> ActualizarAsync(Guid idPublico, string nombre, bool activa, Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AutorizadoAsync(auditoria, cancellationToken))
        {
            return false;
        }

        var consulta = db.Database.IsSqlServer()
            ? db.Set<EntidadFinanciera>().FromSqlInterpolated($"SELECT * FROM [EntidadFinanciera] WITH (UPDLOCK, HOLDLOCK) WHERE [IdPublico] = {idPublico}")
            : db.Set<EntidadFinanciera>().AsQueryable();
        var entidad = await consulta.SingleOrDefaultAsync(x => x.IdPublico == idPublico, cancellationToken);
        if (entidad is null)
        {
            return false;
        }

        auditoria.Detalle = System.Text.Json.JsonSerializer.Serialize(new { entidad.Codigo, NombreAnterior = entidad.Nombre, ActivaAnterior = entidad.Activa, NombreNuevo = nombre, ActivaNueva = activa });
        entidad.Nombre = nombre;
        entidad.Activa = activa;
        auditoria.Ip = cliente.Ip is { Length: > 45 } ip ? ip[..45] : cliente.Ip;
        db.Auditorias.Add(auditoria);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaccion is not null)
            {
                await transaccion.CommitAsync(cancellationToken);
            }

            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            return false;
        }
    }
    private Task<bool> AutorizadoAsync(Auditoria auditoria, CancellationToken cancellationToken)
    {
        return db.Set<PermisoPlataformaUsuario>().AnyAsync(x => x.UsuarioId == auditoria.UsuarioId && x.Usuario.Activo && x.Usuario.MfaHabilitado && x.Activo && x.Codigo == PermisosPlataforma.PagosConfigurar && (x.ExpiraEl == null || x.ExpiraEl > DateTime.UtcNow), cancellationToken);
    }
}