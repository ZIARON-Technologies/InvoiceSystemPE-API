using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <inheritdoc />
public sealed class DemoRepository(AppDbContext db) : IRepositorioDemo
{
    /// <inheritdoc />
    public async Task CrearAsync(Usuario usuario, Cuenta cuenta, IEnumerable<Producto> productos, IEnumerable<Cliente> clientes, CancellationToken cancellationToken = default)
    {
        db.CuentasUsuarios.Add(new CuentaUsuario { Cuenta = cuenta, Usuario = usuario, EsPropietario = true });
        db.Productos.AddRange(productos);
        db.Clientes.AddRange(clientes);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> EsUsuarioDemoAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        return db.CuentasUsuarios.AsNoTracking().AnyAsync(c => c.Usuario.IdPublico == usuarioIdPublico && c.Cuenta.EsDemo, cancellationToken);
    }

    /// <inheritdoc />
    public Task<DateTime?> VencimientoAsync(int usuarioId, CancellationToken cancellationToken = default)
    {
        return db.CuentasUsuarios.AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId && c.Cuenta.EsDemo)
            .Select(c => c.Cuenta.DemoExpira)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> DesactivarVencidasAsync(DateTime ahora, CancellationToken cancellationToken = default)
    {
        var vencidas = await db.Cuentas
            .Include(c => c.Usuarios).ThenInclude(u => u.Usuario)
            .Where(c => c.EsDemo && c.Activo && c.DemoExpira <= ahora)
            .ToListAsync(cancellationToken);
        foreach (var cuenta in vencidas)
        {
            cuenta.Activo = false;
            foreach (var miembro in cuenta.Usuarios)
            {
                miembro.Usuario.Activo = false;
            }
        }

        var usuarios = vencidas.SelectMany(c => c.Usuarios).Select(u => u.UsuarioId).ToList();
        var tokens = await db.TokensRefresco.Where(t => usuarios.Contains(t.UsuarioId) && t.RevocadoEl == null).ToListAsync(cancellationToken);
        foreach (var token in tokens)
        {
            token.Revocar(ahora, MotivoRevocacion.Seguridad);
        }

        await db.SaveChangesAsync(cancellationToken);
        return vencidas.Count;
    }
}