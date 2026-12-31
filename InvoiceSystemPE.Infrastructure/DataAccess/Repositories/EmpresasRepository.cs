using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

public sealed class EmpresasRepository(AppDbContext db) : IRepositorioEmpresas
{
    /// <inheritdoc />
    public Task<bool> CuentaPropiaActivaAsync(int cuentaId, int usuarioId, CancellationToken cancellationToken = default)
    {
        return db.Cuentas.AsNoTracking().AnyAsync(c => c.Id == cuentaId && c.Activo && c.Usuarios.Any(u => u.UsuarioId == usuarioId && u.EsPropietario && u.Usuario.Activo), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> DesactivarConAuditoriaAsync(int empresaId, Guid propietarioId, DateTime ahora, CancellationToken cancellationToken = default)
    {
        var cuentaId = await db.Empresas.Where(x => x.Id == empresaId).Select(x => (int?)x.CuentaId).SingleOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return false;
        }

        return await EjecutarConBloqueoCuentaAsync(cuentaId.Value, async () =>
        {
            var empresa = await db.Empresas.SingleOrDefaultAsync(x => x.Id == empresaId && x.CuentaId == cuentaId.Value && x.Activo && x.Cuenta.Activo, cancellationToken);
            var propietario = await db.CuentasUsuarios.Include(x => x.Usuario).SingleOrDefaultAsync(x => x.CuentaId == cuentaId.Value && x.EsPropietario && x.Usuario.IdPublico == propietarioId && x.Usuario.Activo, cancellationToken);
            if (empresa is null || propietario is null)
            {
                return false;
            }

            var claves = await db.ApiKeys.Where(x => x.EmpresaId == empresaId && !x.Revocada).ToListAsync(cancellationToken);
            foreach (var clave in claves)
            {
                clave.Revocada = true;
            }

            empresa.Activo = false;
            db.Auditorias.Add(new Auditoria { CuentaId = cuentaId.Value, EmpresaId = empresa.Id, UsuarioId = propietario.UsuarioId, Accion = AccionesAuditoria.EmpresaDesactivada, Entidad = nameof(Empresa), EntidadId = empresa.IdPublico.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { IntegracionesRevocadas = claves.Count }), Fecha = ahora });
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<T> EjecutarConBloqueoCuentaAsync<T>(int cuentaId, Func<Task<T>> operacion, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message034);
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (db.Database.IsSqlServer())
        {
            var existe = await db.Cuentas.FromSql($"SELECT * FROM [Cuenta] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cuentaId}").AsNoTracking().AnyAsync(cancellationToken);
            if (!existe)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message030);
            }
        }

        var resultado = await operacion();
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return resultado;
    }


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
        return db.Empresas.AnyAsync(x => x.Id == empresaId && x.Activo && x.Cuenta.Activo
            && x.Cuenta.Usuarios.Any(u => u.EsPropietario && u.Usuario.Activo && u.Usuario.IdPublico == usuarioIdPublico), cancellationToken);
    }

    public Task<int> ContarAdministradoresActivosAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        return db.EmpresasUsuarios.IgnoreQueryFilters().CountAsync(x => x.EmpresaId == empresaId && x.BajaEl == null && x.Activo && x.Usuario.Activo && x.Perfil.EsAdministrador, cancellationToken);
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