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
    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}