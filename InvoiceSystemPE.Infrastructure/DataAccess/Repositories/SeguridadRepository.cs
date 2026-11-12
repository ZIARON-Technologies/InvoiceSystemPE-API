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
    public Task<int?> CuentaDeEmpresaAsync(int empresaId, CancellationToken cancellationToken = default) =>
        db.Empresas.Where(e => e.Id == empresaId).Select(e => (int?)e.CuentaId).FirstOrDefaultAsync(cancellationToken);

    public Task<List<Perfil>> PerfilesAsync(int cuentaId, CancellationToken cancellationToken = default) =>
        db.Perfiles.Include(p => p.Permisos).Where(p => p.CuentaId == cuentaId)
            .OrderByDescending(p => p.EsAdministrador).ThenBy(p => p.Nombre)
            .ToListAsync(cancellationToken);

    public Task<Perfil?> PerfilAsync(int cuentaId, Guid idPublico, CancellationToken cancellationToken = default) =>
        db.Perfiles.Include(p => p.Permisos).FirstOrDefaultAsync(p => p.CuentaId == cuentaId && p.IdPublico == idPublico, cancellationToken);

    public Task<bool> ExisteNombrePerfilAsync(int cuentaId, string nombre, int? excepto, CancellationToken cancellationToken = default) =>
        db.Perfiles.AnyAsync(p => p.CuentaId == cuentaId && p.Nombre == nombre && p.Id != excepto, cancellationToken);

    public Task<Dictionary<int, int>> UsosPorPerfilAsync(int cuentaId, CancellationToken cancellationToken = default) =>
        db.EmpresasUsuarios.IgnoreQueryFilters()
            .Where(a => a.Perfil.CuentaId == cuentaId)
            .GroupBy(a => a.PerfilId)
            .Select(g => new { g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Cantidad, cancellationToken);

    public void AgregarPerfil(Perfil perfil) => db.Perfiles.Add(perfil);

    public void QuitarPerfil(Perfil perfil) => db.Perfiles.Remove(perfil);

    public void QuitarPermiso(PerfilPermiso permiso) => db.PerfilesPermisos.Remove(permiso);

    public Task<List<EmpresaUsuario>> AccesosAsync(int empresaId, CancellationToken cancellationToken = default) =>
        db.EmpresasUsuarios.IgnoreQueryFilters()
            .Include(a => a.Usuario).Include(a => a.Perfil)
            .Where(a => a.EmpresaId == empresaId)
            .OrderBy(a => a.Usuario.Nombres).ThenBy(a => a.Usuario.Apellidos)
            .ToListAsync(cancellationToken);

    public Task<EmpresaUsuario?> AccesoAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default) =>
        db.EmpresasUsuarios.IgnoreQueryFilters()
            .Include(a => a.Usuario).Include(a => a.Perfil)
            .FirstOrDefaultAsync(a => a.EmpresaId == empresaId && a.Usuario.IdPublico == usuarioIdPublico, cancellationToken);

    public Task<bool> TieneAccesoAsync(int empresaId, int usuarioId, CancellationToken cancellationToken = default) =>
        db.EmpresasUsuarios.IgnoreQueryFilters().AnyAsync(a => a.EmpresaId == empresaId && a.UsuarioId == usuarioId, cancellationToken);

    public void AgregarAcceso(EmpresaUsuario acceso) => db.EmpresasUsuarios.Add(acceso);

    public void QuitarAcceso(EmpresaUsuario acceso) => db.EmpresasUsuarios.Remove(acceso);

    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}