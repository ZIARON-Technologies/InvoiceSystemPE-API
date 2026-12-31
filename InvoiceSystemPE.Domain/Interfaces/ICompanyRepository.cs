using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Empresas emisoras y la cuenta a la que pertenecen.
/// </summary>
public interface ICompanyRepository
{
    /// <summary>Serializa por cuenta la validación y el registro de una empresa.</summary>
    Task<T> RunWithAccountLockAsync<T>(int accountId, Func<Task<T>> operation, CancellationToken cancellationToken = default);

    /// <summary>Comprueba que la cuenta y su titular permanezcan activos.</summary>
    Task<bool> ActiveOwnAccountAsync(int accountId, int userId, CancellationToken cancellationToken = default);

    /// <summary>Desactiva una empresa de su propietario y revoca sus integraciones en una operación auditada.</summary>
    Task<bool> DeactivateWithAuditAsync(int companyId, Guid ownerId, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta de la que el usuario es propietario, con sus perfiles; null si no tiene.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Account> GetOwnAccountAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> ExistsRucInAccountAsync(int accountId, string ruc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega la empresa con el acceso de quien la registra.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="access">Valor de entrada 'access'.</param>
    void Add(Company company, CompanyUser access);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="account">Valor de entrada 'account'.</param>
    /// <param name="owner">Valor de entrada 'owner'.</param>
    void AddAccount(Account account, AccountUser owner);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Company> GetAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene el acceso vigente del usuario a una empresa.</summary>
    Task<CompanyUser> GetAccessAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken = default);

    /// <summary>Indica si el usuario es propietario de la cuenta dueña de la empresa.</summary>
    Task<bool> IsOwnerAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken = default);

    /// <summary>Cuenta administradores activos para proteger el último acceso de la empresa.</summary>
    Task<int> CountActiveAdminsAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}