using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Perfiles y accesos. Las consultas a <see cref="EmpresaUsuario"/> filtran siempre por la empresa recibida
/// (la empresa activa de la sesión) y por eso ignoran el filtro global.
/// </summary>
public sealed class SeguridadRepository(AppDbContext db) : IRepositorioSeguridad
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<int?> CuentaDeEmpresaAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        return db.Empresas.Where(e => e.Id == empresaId).Select(e => (int?)e.CuentaId).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<Perfil>> PerfilesAsync(int cuentaId, CancellationToken cancellationToken = default)
    {
        return db.Perfiles.Include(p => p.Permisos).Where(p => p.CuentaId == cuentaId)
            .OrderByDescending(p => p.EsAdministrador).ThenBy(p => p.Nombre)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Perfil> PerfilAsync(int cuentaId, Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Perfiles.Include(p => p.Permisos).FirstOrDefaultAsync(p => p.CuentaId == cuentaId && p.IdPublico == idPublico, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="nombre">Valor de entrada 'nombre'.</param>
    /// <param name="excepto">Valor de entrada 'excepto'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExisteNombrePerfilAsync(int cuentaId, string nombre, int? excepto, CancellationToken cancellationToken = default)
    {
        return db.Perfiles.AnyAsync(p => p.CuentaId == cuentaId && p.Nombre == nombre && p.Id != excepto, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Dictionary<int, int>> UsosPorPerfilAsync(int cuentaId, CancellationToken cancellationToken = default)
    {
        return db.EmpresasUsuarios.IgnoreQueryFilters()
            .Where(a => a.Perfil.CuentaId == cuentaId && a.BajaEl == null)
            .GroupBy(a => a.PerfilId)
            .Select(g => new { g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Cantidad, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="perfil">Valor de entrada 'perfil'.</param>
    public void AgregarPerfil(Perfil perfil)
    {
        db.Perfiles.Add(perfil);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="perfil">Valor de entrada 'perfil'.</param>
    public void QuitarPerfil(Perfil perfil)
    {
        db.Perfiles.Remove(perfil);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="permiso">Valor de entrada 'permiso'.</param>
    public void QuitarPermiso(PerfilPermiso permiso)
    {
        db.PerfilesPermisos.Remove(permiso);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<EmpresaUsuario>> AccesosAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        return db.EmpresasUsuarios.IgnoreQueryFilters()
            .Include(a => a.Usuario).Include(a => a.Perfil)
            .Where(a => a.EmpresaId == empresaId && a.BajaEl == null)
            .OrderBy(a => a.Usuario.Nombres).ThenBy(a => a.Usuario.ApellidoPaterno).ThenBy(a => a.Usuario.ApellidoMaterno)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<EmpresaUsuario> AccesoAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        return db.EmpresasUsuarios.IgnoreQueryFilters()
            .Include(a => a.Usuario).Include(a => a.Perfil)
            .FirstOrDefaultAsync(a => a.EmpresaId == empresaId && a.BajaEl == null && a.Usuario.IdPublico == usuarioIdPublico, cancellationToken);
    }

    /// <inheritdoc />
    public Task<EmpresaUsuario> AccesoDadoDeBajaAsync(int empresaId, int usuarioId, CancellationToken cancellationToken = default)
    {
        return db.EmpresasUsuarios.IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.EmpresaId == empresaId && a.UsuarioId == usuarioId && a.BajaEl != null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HashSet<int>> AdministrablesAsync(int cuentaId, IReadOnlyCollection<int> usuarioIds, CancellationToken cancellationToken = default)
    {
        // Solo las personas que no son dueñas ni miembros de una cuenta y cuyos accesos (vigentes o de baja) son todos
        // de empresas de esta cuenta: así un administrador nunca restablece la cuenta de alguien que trabaja para otros.
        var ids = await db.Usuarios.AsNoTracking()
            .Where(u => usuarioIds.Contains(u.Id)
                && !u.Cuentas.Any()
                && u.Empresas.All(a => a.Empresa.CuentaId == cuentaId))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        return [.. ids];
    }

    /// <inheritdoc />
    public async Task QuitarAccesosDadosDeBajaAsync(int perfilId, CancellationToken cancellationToken = default)
    {
        var filas = await db.EmpresasUsuarios.IgnoreQueryFilters().Where(a => a.PerfilId == perfilId && a.BajaEl != null).ToListAsync(cancellationToken);
        db.EmpresasUsuarios.RemoveRange(filas);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> TieneAccesoAsync(int empresaId, int usuarioId, CancellationToken cancellationToken = default)
    {
        return db.EmpresasUsuarios.IgnoreQueryFilters().AnyAsync(a => a.EmpresaId == empresaId && a.UsuarioId == usuarioId && a.BajaEl == null, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="acceso">Valor de entrada 'acceso'.</param>
    public void AgregarAcceso(EmpresaUsuario acceso)
    {
        db.EmpresasUsuarios.Add(acceso);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}