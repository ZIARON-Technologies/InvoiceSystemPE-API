using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Perfiles de una cuenta y accesos de los usuarios a una empresa.
/// </summary>
public interface ISecurityRepository
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<int?> CompanyAccountAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Perfiles de la cuenta con sus permisos, por nombre.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<Role>> RolesAsync(int accountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Role> RoleAsync(int accountId, Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="name">Valor de entrada 'name'.</param>
    /// <param name="except">Valor de entrada 'except'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> ExistsRoleNameAsync(int accountId, string name, int? except, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuántos accesos (en todas las empresas de la cuenta) usan cada perfil.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Dictionary<int, int>> UsesByRoleAsync(int accountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="role">Valor de entrada 'role'.</param>
    void AddRole(Role role);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="role">Valor de entrada 'role'.</param>
    void RemoveRole(Role role);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="permission">Valor de entrada 'permission'.</param>
    void RemovePermission(RolePermission permission);

    /// <summary>
    /// Accesos a la empresa, con el usuario y el perfil.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<CompanyUser>> AccessesAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<CompanyUser> AccessAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> HasAccessAsync(int companyId, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="access">Valor de entrada 'access'.</param>
    void AddAccess(CompanyUser access);

    /// <summary>Acceso dado de baja (para reactivarlo al volver a dar acceso), o null.</summary>
    /// <param name="companyId">Empresa.</param>
    /// <param name="userId">Usuario.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La fila de baja, o null.</returns>
    Task<CompanyUser> VoidingGivenAccessAsync(int companyId, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// De los usuarios dados, los que un administrador de la cuenta puede restablecer: no son dueños ni miembros de
    /// ninguna cuenta y todos sus accesos son de empresas de esta cuenta.
    /// </summary>
    /// <param name="accountId">Cuenta dueña de la empresa activa.</param>
    /// <param name="userIds">Usuarios a revisar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Los identificadores administrables.</returns>
    Task<HashSet<int>> ManageableAsync(int accountId, IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default);

    /// <summary>Comprueba si existen accesos históricos o vigentes que usan el perfil.</summary>
    /// <param name="roleId">Perfil.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Indica si existe algún acceso vinculado.</returns>
    Task<bool> HasHistoricalAccessesAsync(int roleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}