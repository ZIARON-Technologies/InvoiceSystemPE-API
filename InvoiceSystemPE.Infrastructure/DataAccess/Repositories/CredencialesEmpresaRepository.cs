using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

public sealed class CredencialesEmpresaRepository(AppDbContext db) : IRepositorioCredencialesEmpresa
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<EmpresaCredencial> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        return db.EmpresasCredenciales.FirstOrDefaultAsync(x => x.EmpresaId == empresaId, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="credencial">Valor de entrada 'credencial'.</param>
    public void Agregar(EmpresaCredencial credencial)
    {
        db.EmpresasCredenciales.Add(credencial);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> EmpresaActivaAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        return db.Empresas.AnyAsync(x => x.Id == empresaId && x.Activo && x.Cuenta.Activo, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> GuardarSiEmpresaActivaAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        var cuentaId = await db.Empresas.Where(x => x.Id == empresaId).Select(x => (int?)x.CuentaId).SingleOrDefaultAsync(cancellationToken);
        if (cuentaId is null)
        {
            return false;
        }

        return await new EmpresasRepository(db).EjecutarConBloqueoCuentaAsync(cuentaId.Value, async () =>
        {
            if (!await EmpresaActivaAsync(empresaId, cancellationToken))
            {
                return false;
            }

            await db.SaveChangesAsync(cancellationToken);
            return true;
        }, cancellationToken);
    }
}