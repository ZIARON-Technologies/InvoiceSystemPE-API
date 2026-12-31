using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Seguridad de la empresa activa: perfiles (de la cuenta dueña de la empresa) y usuarios con acceso.
/// Reglas: nadie cambia ni quita su propio acceso, y la empresa siempre conserva un administrador activo.
/// </summary>
public interface ISecurityService
{
    /// <summary>
    /// Permisos de empresa agrupados, con sus nombres en el idioma de la solicitud.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los grupos de permisos.</returns>
    Task<ApiResponse<IReadOnlyList<PermissionGroupOption>>> ListPermissionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<RoleDetail>>> RolesAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Identificador público de quien administra la seguridad.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<RoleDetail>> CreateRoleAsync(int companyId, Guid currentUser, AccessRoleData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Identificador público de quien administra la seguridad.</param>
    /// <param name="publicIdRole">Valor de entrada 'publicIdRole'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<RoleDetail>> UpdateRoleAsync(int companyId, Guid currentUser, Guid publicIdRole, AccessRoleData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Identificador público de quien administra la seguridad.</param>
    /// <param name="publicIdRole">Valor de entrada 'publicIdRole'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<bool>> DeleteRoleAsync(int companyId, Guid currentUser, Guid publicIdRole, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Valor de entrada 'currentUser'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<CompanyUserSummary>>> UsersAsync(int companyId, Guid currentUser, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Valor de entrada 'currentUser'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<AddedUser>> AddUserAsync(int companyId, Guid currentUser, NewAccessData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Valor de entrada 'currentUser'.</param>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CompanyUserSummary>> UpdateAccessAsync(int companyId, Guid currentUser, Guid userPublicId, AccessData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Valor de entrada 'currentUser'.</param>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<bool>> RemoveAccessAsync(int companyId, Guid currentUser, Guid userPublicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restablece el acceso de una persona que perdió su contraseña temporal, su contraseña o su teléfono: genera una
    /// contraseña temporal nueva, desactiva la verificación en dos pasos y cierra sus sesiones. Solo para personas
    /// cuyas cuentas administra esta cuenta (no dueñas de otra cuenta ni con accesos en empresas ajenas); nunca la
    /// propia.
    /// </summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="currentUser">Quien restablece.</param>
    /// <param name="userPublicId">Persona a restablecer.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La contraseña temporal nueva.</returns>
    Task<ApiResponse<ResetAccess>> ResetAccessAsync(int companyId, Guid currentUser, Guid userPublicId, CancellationToken cancellationToken = default);
}