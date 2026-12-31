using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Consulta de autorización de plataforma directamente en la base de datos.</summary>
public sealed class PermisosPlataformaRepository(AppDbContext db, IClienteActual cliente = null, TimeProvider reloj = null) : IRepositorioPermisosPlataforma
{
    /// <inheritdoc />
    public async Task<bool> InicializarAsync(Guid usuarioIdPublico, string ticket, string operador, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message041);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        await BloquearAsignacionesAsync(cancellationToken);
        if (await db.Set<PermisoPlataformaUsuario>().AnyAsync(x => x.Codigo == PermisosPlataforma.PermisosAdministrar, cancellationToken))
        {
            return false;
        }

        var usuario = await db.Usuarios.SingleOrDefaultAsync(x => x.IdPublico == usuarioIdPublico && x.Activo && x.MfaHabilitado, cancellationToken);
        if (usuario is null)
        {
            return false;
        }

        db.Set<PermisoPlataformaUsuario>().Add(new PermisoPlataformaUsuario { UsuarioId = usuario.Id, Codigo = PermisosPlataforma.PermisosAdministrar });
        db.Auditorias.Add(new Auditoria { UsuarioId = usuario.Id, Accion = "plataforma.permisos.inicializar", Entidad = nameof(PermisoPlataformaUsuario), EntidadId = usuario.IdPublico.ToString(), Fecha = ahoraUtc, Detalle = System.Text.Json.JsonSerializer.Serialize(new { ticket, operador }) });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <inheritdoc />
    public async Task<bool> CambiarAsync(Guid actorId, Guid usuarioIdPublico, string codigo, bool activo, DateTime? expiraEl, string motivo, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        if (actorId == usuarioIdPublico || db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            return false;
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        await BloquearAsignacionesAsync(cancellationToken);
        var instanteActual = (reloj ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        var actorAutorizado = await db.Set<PermisoPlataformaUsuario>().AnyAsync(x => x.Usuario.IdPublico == actorId && x.Usuario.Activo && x.Usuario.MfaHabilitado && x.Codigo == PermisosPlataforma.PermisosAdministrar && x.Activo && (x.ExpiraEl == null || x.ExpiraEl > instanteActual), cancellationToken);
        var actor = await db.Usuarios.SingleOrDefaultAsync(x => x.IdPublico == actorId && x.Activo, cancellationToken);
        var destinatario = await db.Usuarios.SingleOrDefaultAsync(x => x.IdPublico == usuarioIdPublico && (!activo || x.Activo && x.MfaHabilitado), cancellationToken);
        if (!actorAutorizado || actor is null || destinatario is null || activo && expiraEl is not null && expiraEl <= instanteActual)
        {
            return false;
        }

        var permiso = await db.Set<PermisoPlataformaUsuario>().SingleOrDefaultAsync(x => x.UsuarioId == destinatario.Id && x.Codigo == codigo, cancellationToken);
        if (permiso is null)
        {
            if (!activo)
            {
                return false;
            }

            permiso = new PermisoPlataformaUsuario { UsuarioId = destinatario.Id, Codigo = codigo };
            db.Set<PermisoPlataformaUsuario>().Add(permiso);
        }

        var anterior = new { permiso.Activo, permiso.ExpiraEl };
        permiso.Activo = activo;
        permiso.ExpiraEl = activo ? expiraEl : null;
        db.Auditorias.Add(new Auditoria { UsuarioId = actor.Id, Accion = activo ? "plataforma.permisos.conceder" : "plataforma.permisos.revocar", Entidad = nameof(PermisoPlataformaUsuario), EntidadId = usuarioIdPublico.ToString(), Fecha = instanteActual, Ip = cliente?.Ip is { Length: > 45 } ip ? ip[..45] : cliente?.Ip, Detalle = System.Text.Json.JsonSerializer.Serialize(new { codigo, anterior, activo, expiraEl, motivo }) });
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }

    private async Task BloquearAsignacionesAsync(CancellationToken cancellationToken)
    {
        if (db.Database.IsSqlServer())
        {
            await db.Database.ExecuteSqlRawAsync("SELECT COUNT_BIG(*) FROM [PermisoPlataformaUsuario] WITH (TABLOCKX, HOLDLOCK)", cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ListarVigentesAsync(Guid usuarioIdPublico, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        return await db.Set<PermisoPlataformaUsuario>().AsNoTracking()
            .Where(x => x.Usuario.IdPublico == usuarioIdPublico && x.Usuario.Activo && x.Usuario.MfaHabilitado && x.Activo && (x.ExpiraEl == null || x.ExpiraEl > ahoraUtc))
            .Select(x => x.Codigo).OrderBy(x => x).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<UsuarioPermisosPlataforma> BuscarPorCorreoAsync(Guid actorId, string correo, DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        var actor = await db.Usuarios.AsNoTracking().Where(x => x.IdPublico == actorId).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        var usuario = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(x => x.Correo == correo, cancellationToken);
        db.Auditorias.Add(new Auditoria { UsuarioId = actor, Accion = "plataforma.permisos.buscar", Entidad = nameof(Usuario), EntidadId = usuario?.IdPublico.ToString(), Fecha = ahoraUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (usuario is null)
        {
            return null;
        }

        var permisos = await VigentesAsync(db.Set<PermisoPlataformaUsuario>().Where(x => x.UsuarioId == usuario.Id), ahoraUtc, cancellationToken);
        return Mapear(usuario, permisos);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UsuarioPermisosPlataforma>> ListarAsignadosAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default)
    {
        var permisos = await VigentesAsync(db.Set<PermisoPlataformaUsuario>(), ahoraUtc, cancellationToken);
        return [.. permisos.GroupBy(x => x.UsuarioId)
            .Select(g => Mapear(g.First().Usuario, g))
            .OrderBy(x => x.Nombre, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>Datos visibles de la persona y sus permisos vigentes.</summary>
    private static UsuarioPermisosPlataforma Mapear(Usuario usuario, IEnumerable<PermisoPlataformaUsuario> permisos)
    {
        return new UsuarioPermisosPlataforma(usuario.IdPublico, $"{usuario.Nombres} {usuario.ApellidoPaterno}".Trim(), usuario.Correo, usuario.Activo, usuario.MfaHabilitado,
            [.. permisos.Select(x => new PermisoPlataformaAsignado(x.Codigo, x.ExpiraEl))]);
    }

    /// <summary>Permisos activos y no vencidos, con su usuario, ordenados por código.</summary>
    private static Task<List<PermisoPlataformaUsuario>> VigentesAsync(IQueryable<PermisoPlataformaUsuario> consulta, DateTime ahoraUtc, CancellationToken cancellationToken)
    {
        return consulta.AsNoTracking().Include(x => x.Usuario)
            .Where(x => x.Activo && (x.ExpiraEl == null || x.ExpiraEl > ahoraUtc))
            .OrderBy(x => x.Codigo).ToListAsync(cancellationToken);
    }
}