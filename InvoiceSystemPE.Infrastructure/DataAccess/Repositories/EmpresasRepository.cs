using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

public sealed class EmpresasRepository(AppDbContext db) : IRepositorioEmpresas
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Cuenta> ObtenerCuentaPropiaAsync(int usuarioId, CancellationToken cancellationToken = default)
    {
        return db.Cuentas.Include(c => c.Perfiles)
            .Where(c => c.Usuarios.Any(u => u.UsuarioId == usuarioId && u.EsPropietario))
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExisteRucEnCuentaAsync(int cuentaId, string ruc, CancellationToken cancellationToken = default)
    {
        return db.Empresas.AnyAsync(e => e.CuentaId == cuentaId && e.Ruc == ruc, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="acceso">Valor de entrada 'acceso'.</param>
    public void Agregar(Empresa empresa, EmpresaUsuario acceso)
    {
        db.Empresas.Add(empresa);
        acceso.Empresa = empresa;
        db.EmpresasUsuarios.Add(acceso);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuenta">Valor de entrada 'cuenta'.</param>
    /// <param name="propietario">Valor de entrada 'propietario'.</param>
    public void AgregarCuenta(Cuenta cuenta, CuentaUsuario propietario)
    {
        propietario.Cuenta = cuenta;
        db.CuentasUsuarios.Add(propietario);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Empresa> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        return db.Empresas.FirstOrDefaultAsync(e => e.Id == empresaId, cancellationToken);
    }

    public Task<EmpresaUsuario> ObtenerAccesoAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        return db.EmpresasUsuarios.IgnoreQueryFilters().Include(x => x.Perfil)
            .FirstOrDefaultAsync(x => x.EmpresaId == empresaId && x.BajaEl == null && x.Usuario.IdPublico == usuarioIdPublico, cancellationToken);
    }

    public Task<bool> EsPropietarioAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        return db.Empresas.AnyAsync(x => x.Id == empresaId && x.Cuenta.Usuarios.Any(u => u.EsPropietario && u.Usuario.IdPublico == usuarioIdPublico), cancellationToken);
    }

    public Task<int> ContarAdministradoresActivosAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        return db.EmpresasUsuarios.IgnoreQueryFilters().CountAsync(x => x.EmpresaId == empresaId && x.BajaEl == null && x.Activo && x.Perfil.EsAdministrador, cancellationToken);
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