using InvoiceSystemPE.Domain.Entities;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Credenciales SUNAT de la empresa (usuario SOL y certificado), siempre cifradas.
/// </summary>
public interface ICompanyCredentialRepository
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<CompanyCredential> GetAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="credential">Valor de entrada 'credential'.</param>
    void Add(CompanyCredential credential);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> SaveActiveCompanyIfAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>Comprueba que la empresa y su cuenta estén habilitadas.</summary>
    Task<bool> ActiveCompanyAsync(int companyId, CancellationToken cancellationToken = default);
}