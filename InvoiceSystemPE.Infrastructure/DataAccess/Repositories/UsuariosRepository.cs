using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Seguridad;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Usuarios, sesiones y accesos a empresas. Las consultas a <see cref="EmpresaUsuario"/> ignoran el filtro por
/// empresa activa a propósito: aquí se busca entre TODAS las empresas del usuario, siempre filtrando por él.
/// </summary>
public sealed class UsuariosRepository(AppDbContext db) : IRepositorioUsuarios
{
    /// <summary>Intercalación sin distinción de mayúsculas ni tildes, para buscar "polleria" y hallar "Pollería".</summary>
    private const string SinTildes = "Latin1_General_CI_AI";

    public Task<bool> ExisteCorreoAsync(string correo, CancellationToken cancellationToken = default) =>
        db.Usuarios.AnyAsync(u => u.Correo == correo, cancellationToken);

    public Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken cancellationToken = default) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo, cancellationToken);

    public Task<Usuario?> ObtenerPorIdPublicoAsync(Guid idPublico, CancellationToken cancellationToken = default) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.IdPublico == idPublico, cancellationToken);

    public async Task RegistrarAsync(Usuario usuario, Cuenta cuenta, CancellationToken cancellationToken = default)
    {
        db.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
        await db.SaveChangesAsync(cancellationToken);
    }

    public void Agregar(Usuario usuario) => db.Usuarios.Add(usuario);

    public Task<TokenRefresco?> ObtenerTokenAsync(string hashToken, CancellationToken cancellationToken = default) =>
        db.TokensRefresco.Include(t => t.Usuario).FirstOrDefaultAsync(t => t.HashToken == hashToken, cancellationToken);

    public void AgregarToken(TokenRefresco token) => db.TokensRefresco.Add(token);

    public async Task RevocarTokensAsync(int usuarioId, DateTime ahora, MotivoRevocacion motivo, long? excepto = null, CancellationToken cancellationToken = default)
    {
        var vigentes = await db.TokensRefresco
            .Where(t => t.UsuarioId == usuarioId && t.RevocadoEl == null && t.Id != excepto)
            .ToListAsync(cancellationToken);
        foreach (var token in vigentes)
        {
            token.Revocar(ahora, motivo);
        }
    }

    public Task<bool> SesionVigenteAsync(Guid sesion, DateTime ahora, CancellationToken cancellationToken = default) =>
        db.TokensRefresco.AnyAsync(t => t.Sesion == sesion && t.RevocadoEl == null && t.Expira > ahora, cancellationToken);

    public async Task<AccesoEmpresa?> ObtenerAccesoAsync(int usuarioId, Guid empresaIdPublico, CancellationToken cancellationToken = default) =>
        AComoAcceso(await Proyectar(Accesos(usuarioId).Where(a => a.Empresa.IdPublico == empresaIdPublico)).FirstOrDefaultAsync(cancellationToken));

    public async Task<AccesoEmpresa?> ObtenerAccesoAsync(int usuarioId, int empresaId, CancellationToken cancellationToken = default) =>
        AComoAcceso(await Proyectar(Accesos(usuarioId).Where(a => a.EmpresaId == empresaId)).FirstOrDefaultAsync(cancellationToken));

    public async Task<AccesoEmpresa?> ObtenerAccesoRecienteAsync(int usuarioId, CancellationToken cancellationToken = default) =>
        AComoAcceso(await Proyectar(PorUso(Accesos(usuarioId))).FirstOrDefaultAsync(cancellationToken));

    public async Task MarcarUsoAsync(int usuarioId, int empresaId, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var acceso = await db.EmpresasUsuarios.IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.UsuarioId == usuarioId && a.EmpresaId == empresaId, cancellationToken);
        if (acceso is not null)
        {
            acceso.UltimoUso = ahora;
        }
    }

    public async Task<PaginaEmpresas> BuscarEmpresasAsync(int usuarioId, string? texto, int top, int saltar = 0, CancellationToken cancellationToken = default)
    {
        var consulta = Accesos(usuarioId);
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var patron = $"%{EscaparLike(texto)}%";
            var buscado = texto.Trim().ToUpperInvariant();
            // La intercalación sin tildes es de SQL Server; la base en memoria de las pruebas compara en mayúsculas.
            consulta = db.Database.IsRelational()
                ? consulta.Where(a =>
                    EF.Functions.Like(a.Empresa.Ruc, patron)
                    || EF.Functions.Like(EF.Functions.Collate(a.Empresa.RazonSocial, SinTildes), patron))
                : consulta.Where(a => a.Empresa.Ruc.Contains(buscado) || a.Empresa.RazonSocial.ToUpper().Contains(buscado));
        }

        var total = await consulta.CountAsync(cancellationToken);
        var filas = await Proyectar(PorUso(consulta).Skip(saltar).Take(top)).ToListAsync(cancellationToken);
        return new PaginaEmpresas(filas.Select(f => AComoAcceso(f)!).ToList(), total);
    }

    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);

    /// <summary>Accesos activos del usuario a empresas activas.</summary>
    private IQueryable<EmpresaUsuario> Accesos(int usuarioId) =>
        db.EmpresasUsuarios.IgnoreQueryFilters()
            .Where(a => a.UsuarioId == usuarioId && a.Activo && a.Empresa.Activo);

    /// <summary>Las usadas más recientemente primero; las nunca usadas, por razón social.</summary>
    private static IOrderedQueryable<EmpresaUsuario> PorUso(IQueryable<EmpresaUsuario> consulta) =>
        consulta.OrderBy(a => a.UltimoUso == null).ThenByDescending(a => a.UltimoUso).ThenBy(a => a.Empresa.RazonSocial);

    private sealed record FilaAcceso(int EmpresaId, Guid IdPublico, string Ruc, string RazonSocial, string Perfil, bool EsAdministrador, List<string> Permisos);

    private static IQueryable<FilaAcceso> Proyectar(IQueryable<EmpresaUsuario> consulta) =>
        consulta.Select(a => new FilaAcceso(a.EmpresaId, a.Empresa.IdPublico, a.Empresa.Ruc, a.Empresa.RazonSocial,
            a.Perfil.Nombre, a.Perfil.EsAdministrador, a.Perfil.Permisos.Select(p => p.Permiso).ToList()));

    /// <summary>El perfil administrador tiene todos los permisos, también los que se agreguen después.</summary>
    private static AccesoEmpresa? AComoAcceso(FilaAcceso? f) =>
        f is null ? null : new AccesoEmpresa(f.EmpresaId, f.IdPublico, f.Ruc, f.RazonSocial, f.Perfil,
            f.EsAdministrador ? Permisos.Todos : Permisos.Todos.Where(f.Permisos.Contains).ToList());

    /// <summary>Evita que %, _ o [ escritos por el usuario actúen como comodines.</summary>
    private static string EscaparLike(string texto) =>
        texto.Replace("[", "[[]", StringComparison.Ordinal).Replace("%", "[%]", StringComparison.Ordinal).Replace("_", "[_]", StringComparison.Ordinal);
}