using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

public sealed class EmpresasRepository(AppDbContext db) : IRepositorioEmpresas
{
    public Task<Cuenta?> ObtenerCuentaPropiaAsync(int usuarioId, CancellationToken cancellationToken = default) =>
        db.Cuentas.Include(c => c.Perfiles)
            .Where(c => c.Usuarios.Any(u => u.UsuarioId == usuarioId && u.EsPropietario))
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> ExisteRucEnCuentaAsync(int cuentaId, string ruc, CancellationToken cancellationToken = default) =>
        db.Empresas.AnyAsync(e => e.CuentaId == cuentaId && e.Ruc == ruc, cancellationToken);

    public void Agregar(Empresa empresa, EmpresaUsuario acceso)
    {
        db.Empresas.Add(empresa);
        acceso.Empresa = empresa;
        db.EmpresasUsuarios.Add(acceso);
    }

    public void AgregarCuenta(Cuenta cuenta, CuentaUsuario propietario)
    {
        propietario.Cuenta = cuenta;
        db.CuentasUsuarios.Add(propietario);
    }

    public Task<Empresa?> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default) =>
        db.Empresas.FirstOrDefaultAsync(e => e.Id == empresaId, cancellationToken);

    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}