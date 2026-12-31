using InvoiceSystemPE.Domain.Entities;
namespace InvoiceSystemPE.Domain.Interfaces;

public interface IRepositorioCredencialesEmpresa
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<EmpresaCredencial> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="credencial">Valor de entrada 'credencial'.</param>
    void Agregar(EmpresaCredencial credencial);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> GuardarSiEmpresaActivaAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>Comprueba que la empresa y su cuenta estén habilitadas.</summary>
    Task<bool> EmpresaActivaAsync(int empresaId, CancellationToken cancellationToken = default);
}