using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Application.Localization;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Seguridad de la empresa activa: perfiles (de la cuenta dueña de la empresa) y usuarios con acceso.
/// Reglas: nadie cambia ni quita su propio acceso, y la empresa siempre conserva un administrador activo.
/// </summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Dependencias inyectadas: repositorios de seguridad, cuentas y suscripciones, avisos, auditoría, invitaciones y reloj.")]
public sealed class SecurityService(
    ISecurityRepository securityRepository,
    ICompanyRepository companyRepository,
    IUserRepository userRepository,
    IAccountSecurityRepository accountSecurityRepository,
    ISubscriptionService subscriptions,
    IPasswordHasher hasher,
    ISecurityNotifier notices,
    IAuditLog audit,
    IUserInvitations invitations,
    IPermissionCatalogRepository permissionCatalog,
    IRequestLanguage requestLanguage,
    TimeProvider clock) : ISecurityService
{
    /// <summary>
    /// Permisos de empresa agrupados, con sus nombres en el idioma de la solicitud.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los grupos de permisos.</returns>
    public async Task<ApiResponse<IReadOnlyList<PermissionGroupOption>>> ListPermissionsAsync(CancellationToken cancellationToken = default)
    {
        var groups = await permissionCatalog.GetGroupsAsync(await requestLanguage.GetAsync(cancellationToken), cancellationToken);

        return ApiResponse<IReadOnlyList<PermissionGroupOption>>.Ok(groups, AppResponseMessages.EndpointOperations.SecurityListPermissions, AppResponseCodes.Messages.EndpointOperations.SecurityListPermissions);
    }

    /// <summary>
    /// Define el valor constante FoundNotCompany.
    /// </summary>
    private const string FoundNotCompany = AppResponseMessages.ControllerValidation.Message003;
    private const string Name = "name";
    /// <summary>Mensaje cuando se pierde el permiso de administrar usuarios.</summary>
    private const string MessageWithoutUserPermission = AppResponseMessages.SharedErrors.UserAdministrationDenied;

    // ---------------------------------------------------------------- Perfiles
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<RoleDetail>>> RolesAsync(int companyId, CancellationToken cancellationToken = default)
    {
        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is not { } accountId)
        {
            return ApiResponse<IReadOnlyList<RoleDetail>>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
        }
        var roles = await securityRepository.RolesAsync(accountId, cancellationToken);
        var uses = await securityRepository.UsesByRoleAsync(accountId, cancellationToken);
        var codes = await permissionCatalog.GetCodesAsync(cancellationToken);

        return ApiResponse<IReadOnlyList<RoleDetail>>.Ok([.. roles.Select(p => Map(p, uses.GetValueOrDefault(p.Id), codes))], AppResponseMessages.EndpointOperations.SecurityListRoles, AppResponseCodes.Messages.EndpointOperations.SecurityListRoles);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Identificador público de quien administra la seguridad.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<RoleDetail>> CreateRoleAsync(int companyId, Guid currentUser, AccessRoleData data, CancellationToken cancellationToken = default)
    {
        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is not { } accountId)
        {
            return ApiResponse<RoleDetail>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await companyRepository.RunWithAccountLockAsync(accountId, async () =>
        {
            if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) != accountId)
            {
                return ApiResponse<RoleDetail>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await CanManageSecurityAsync(companyId, currentUser, cancellationToken))
            {
                return ApiResponse<RoleDetail>.Forbidden(MessageWithoutUserPermission, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var codes = await permissionCatalog.GetCodesAsync(cancellationToken);
            var (name, description, permissions, errors) = ValidateRole(data, codes);
            if (errors.Count == 0 && await securityRepository.ExistsRoleNameAsync(accountId, name, null, cancellationToken))
            {
                errors.SetError(Name, AppResponseMessages.BusinessErrors.Validation068, AppResponseCodes.Messages.BusinessErrors.Validation068);
            }

            if (errors.Count > 0)
            {
                return ApiResponse<RoleDetail>.Invalid(errors);
            }

            var role = new Role
            {
                AccountId = accountId,
                Name = name,
                Description = description,
                Permissions = [.. permissions.Select(p => new RolePermission { Permission = p })]
            };
            securityRepository.AddRole(role);
            await securityRepository.SaveChangesAsync(cancellationToken);
            await audit.RegisterOperationAsync(AuditActions.CreatedRole, companyId, nameof(Role), role.PublicId.ToString(), new { role.Name, Permissions = role.Permissions.Count }, cancellationToken);

            return ApiResponse<RoleDetail>.Ok(Map(role, 0, codes), AppResponseMessages.EndpointOperations.SecurityCreateRole, AppResponseCodes.Messages.EndpointOperations.SecurityCreateRole);
        }, cancellationToken);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Identificador público de quien administra la seguridad.</param>
    /// <param name="publicIdRole">Valor de entrada 'publicIdRole'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public async Task<ApiResponse<RoleDetail>> UpdateRoleAsync(int companyId, Guid currentUser, Guid publicIdRole, AccessRoleData data, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is not { } accountId)
        {
            return ApiResponse<RoleDetail>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await companyRepository.RunWithAccountLockAsync(accountId, async () =>
        {
            if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) != accountId)
            {
                return ApiResponse<RoleDetail>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await CanManageSecurityAsync(companyId, currentUser, cancellationToken))
            {
                return ApiResponse<RoleDetail>.Forbidden(MessageWithoutUserPermission, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var role = await securityRepository.RoleAsync(accountId, publicIdRole, cancellationToken);
            if (role is null)
            {
                return ApiResponse<RoleDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound015, AppResponseCodes.Messages.BusinessErrors.NotFound015);
            }

            if (role.IsAdmin)
            {
                return ApiResponse<RoleDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden004, AppResponseCodes.Messages.BusinessErrors.Forbidden004);
            }

            var codes = await permissionCatalog.GetCodesAsync(cancellationToken);
            var (name, description, permissions, errors) = ValidateRole(data, codes);
            if (errors.Count == 0 && await securityRepository.ExistsRoleNameAsync(accountId, name, role.Id, cancellationToken))
            {
                errors.SetError("name", AppResponseMessages.BusinessErrors.Validation068, AppResponseCodes.Messages.BusinessErrors.Validation068);
            }

            if (errors.Count > 0)
            {
                return ApiResponse<RoleDetail>.Invalid(errors);
            }

            role.Name = name;
            role.Description = description;
            foreach (var leftOver in role.Permissions.Where(p => !permissions.Contains(p.Permission)).ToList())
            {
                role.Permissions.Remove(leftOver);
                securityRepository.RemovePermission(leftOver);
            }

            foreach (var missing in permissions.Where(p => role.Permissions.All(x => x.Permission != p)))
            {
                role.Permissions.Add(new RolePermission { Permission = missing });
            }

            await securityRepository.SaveChangesAsync(cancellationToken);
            await audit.RegisterOperationAsync(AuditActions.UpdatedRole, companyId, nameof(Role), role.PublicId.ToString(), new { role.Name, Permissions = role.Permissions.Count }, cancellationToken);
            var uses = await securityRepository.UsesByRoleAsync(accountId, cancellationToken);

            return ApiResponse<RoleDetail>.Ok(Map(role, uses.GetValueOrDefault(role.Id), codes), AppResponseMessages.EndpointOperations.SecurityUpdateRole, AppResponseCodes.Messages.EndpointOperations.SecurityUpdateRole);
        }, cancellationToken);
    }

    /// <summary>
    /// Elimina el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Identificador público de quien administra la seguridad.</param>
    /// <param name="publicIdRole">Valor de entrada 'publicIdRole'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<bool>> DeleteRoleAsync(int companyId, Guid currentUser, Guid publicIdRole, CancellationToken cancellationToken = default)
    {
        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is not { } accountId)
        {
            return ApiResponse<bool>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await companyRepository.RunWithAccountLockAsync(accountId, async () =>
        {
            if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) != accountId)
            {
                return ApiResponse<bool>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await CanManageSecurityAsync(companyId, currentUser, cancellationToken))
            {
                return ApiResponse<bool>.Forbidden(MessageWithoutUserPermission, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var role = await securityRepository.RoleAsync(accountId, publicIdRole, cancellationToken);
            if (role is null)
            {
                return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound015, AppResponseCodes.Messages.BusinessErrors.NotFound015);
            }

            if (role.IsAdmin)
            {
                return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden005, AppResponseCodes.Messages.BusinessErrors.Forbidden005);
            }

            var uses = await securityRepository.UsesByRoleAsync(accountId, cancellationToken);
            if (uses.GetValueOrDefault(role.Id) > 0)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict026, AppResponseCodes.Messages.BusinessErrors.Conflict026);
            }

            if (await securityRepository.HasHistoricalAccessesAsync(role.Id, cancellationToken))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict027, AppResponseCodes.Messages.BusinessErrors.Conflict027);
            }

            securityRepository.RemoveRole(role);
            await securityRepository.SaveChangesAsync(cancellationToken);
            await audit.RegisterOperationAsync(AuditActions.DeletedRole, companyId, nameof(Role), role.PublicId.ToString(), new { role.Name }, cancellationToken);

            return ApiResponse<bool>.Ok(true);
        }, cancellationToken);
    }

    // ---------------------------------------------------------------- Usuarios de la empresa
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Valor de entrada 'currentUser'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<CompanyUserSummary>>> UsersAsync(int companyId, Guid currentUser, CancellationToken cancellationToken = default)
    {
        var accesses = await securityRepository.AccessesAsync(companyId, cancellationToken);
        var manageableItems = await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is { } accountId
            ? await securityRepository.ManageableAsync(accountId, [.. accesses.Select(a => a.UserId)], cancellationToken)
            : [];

        return ApiResponse<IReadOnlyList<CompanyUserSummary>>.Ok([.. accesses.Select(a => Map(a, currentUser, manageableItems.Contains(a.UserId)))], AppResponseMessages.EndpointOperations.SecurityListUsers, AppResponseCodes.Messages.EndpointOperations.SecurityListUsers);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Valor de entrada 'currentUser'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<AddedUser>> AddUserAsync(int companyId, Guid currentUser, NewAccessData data, CancellationToken cancellationToken = default)
    {
        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is not { } accountId)
        {
            return ApiResponse<AddedUser>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await companyRepository.RunWithAccountLockAsync(accountId, () => AddUserInAccountAsync(accountId, companyId, currentUser, data, cancellationToken), cancellationToken);
    }

    /// <summary>Valida el cupo y registra el acceso dentro del bloqueo de la cuenta.</summary>
#pragma warning disable S3776
    private async Task<ApiResponse<AddedUser>> AddUserInAccountAsync(int accountId, int companyId, Guid currentUser, NewAccessData data, CancellationToken cancellationToken)
#pragma warning restore S3776
    {
        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) != accountId)
        {
            return ApiResponse<AddedUser>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        if (!await CanManageSecurityAsync(companyId, currentUser, cancellationToken))
        {
            return ApiResponse<AddedUser>.Forbidden(MessageWithoutUserPermission, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
        }

        var email = AccountRules.NormalizeEmail(data.Email);
        if (!AccountRules.IsValidEmail(email))
        {
            return ApiResponse<AddedUser>.Invalid("email", AppResponseMessages.BusinessErrors.Validation003, AppResponseCodes.Messages.BusinessErrors.Validation003);
        }

        var role = await securityRepository.RoleAsync(accountId, data.PublicIdRole, cancellationToken);
        if (role is null)
        {
            return ApiResponse<AddedUser>.Invalid("role", AppResponseMessages.BusinessErrors.Validation069, AppResponseCodes.Messages.BusinessErrors.Validation069);
        }

        string temporaryPassword = null;
        string invitationToken = null;
        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        var isNew = user is null;
        if (user is null)
        {
            // Todavía no tiene cuenta. Con correo disponible recibe una invitación para crear su propia contraseña
            // (nadie más la conoce); sin correo, se crea con una contraseña temporal que debe cambiar al entrar.
            var names = TextHelper.Clean(data.Names);
            var paternalSurname = TextHelper.Clean(data.PaternalSurname);
            var maternalSurname = TextHelper.Clean(data.MaternalSurname);
            var errors = new ValidationErrors();
            if (names is null || names.Length > AccountRules.MaxName)
            {
                errors.SetError("names", names is null ? AppResponseMessages.CompanyValidation.UnregisteredUserNamesRequired : AppResponseMessages.Dynamic.MaximumCharacters(AccountRules.MaxName),
                    names is null ? AppResponseCodes.Messages.CompanyValidation.UnregisteredUserNamesRequired : AppResponseCodes.Messages.Dynamic.MaximumCharacters);
            }

            AccountRules.ValidateSurnames(errors, paternalSurname, maternalSurname, AppResponseMessages.ValidationFragments.TheirPossessive);

            if (errors.Count > 0)
            {
                return ApiResponse<AddedUser>.Invalid(errors);
            }

            var password = TemporaryPasswords.Generate();
            user = new AppUser
            {
                Email = email,
                Names = names,
                PaternalSurname = paternalSurname,
                MaternalSurname = maternalSurname,
                PasswordHash = hasher.Generate(password),
                MustChangePassword = !invitations.Available
            };
            if (invitations.Available)
            {
                invitationToken = invitations.Prepare(user);
            }
            else
            {
                temporaryPassword = password;
            }

            userRepository.Add(user);
        }
        else
        {
            if (!user.Active)
            {
                return ApiResponse<AddedUser>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden006, AppResponseCodes.Messages.BusinessErrors.Forbidden006);
            }
            else
            {
                if (await securityRepository.HasAccessAsync(companyId, user.Id, cancellationToken))
                {
                    return ApiResponse<AddedUser>.Conflict(AppResponseMessages.BusinessErrors.Conflict028, AppResponseCodes.Messages.BusinessErrors.Conflict028);
                }
            }
        }
        // Una persona que ya administra la cuenta o accede a otra de sus empresas no vuelve a consumir un cupo.
        var allowed = await subscriptions.CanAddUserAsync(accountId, user.Id == 0 ? null : user.Id, cancellationToken);
        if (!allowed.Status)
        {
            return ApiResponse<AddedUser>.Forbidden(allowed.Message, allowed.MessageCode);
        }

        // Si tuvo acceso y se le quitó, se reactiva la misma fila (conserva su historial).
        var access = user.Id != 0 ? await securityRepository.VoidingGivenAccessAsync(companyId, user.Id, cancellationToken) : null;
        if (access is null)
        {
            access = new CompanyUser { CompanyId = companyId, User = user, Role = role, RoleId = role.Id };
            securityRepository.AddAccess(access);
        }
        else
        {
            access.User = user;
            access.Role = role;
            access.RoleId = role.Id;
            access.Active = true;
            access.VoidedAt = null;
        }

        await securityRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.AddedUser, companyId, nameof(CompanyUser), user.PublicId.ToString(), new { user.Email, Role = role.Name, Invitation = invitationToken is not null }, cancellationToken);

        if (invitations.Available)
        {
            var company = (await companyRepository.GetAsync(companyId, cancellationToken))?.LegalName ?? string.Empty;
            var inviter = (await userRepository.GetByPublicIdAsync(currentUser, cancellationToken))?.FullName ?? string.Empty;
            if (isNew)
            {
                await invitations.SendAsync(user, invitationToken, company, inviter, cancellationToken);
            }
            else
            {
                await invitations.NotifyAccessAsync(user, company, inviter, role.Name, cancellationToken);
            }
        }

        return ApiResponse<AddedUser>.Ok(new AddedUser(Map(access, currentUser), temporaryPassword) { SentInvitation = invitationToken is not null },
            AppResponseMessages.EndpointOperations.SecurityAddUser, AppResponseCodes.Messages.EndpointOperations.SecurityAddUser);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Valor de entrada 'currentUser'.</param>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CompanyUserSummary>> UpdateAccessAsync(int companyId, Guid currentUser, Guid userPublicId, AccessData data, CancellationToken cancellationToken = default)
    {
        if (userPublicId == currentUser)
        {
            return ApiResponse<CompanyUserSummary>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden007, AppResponseCodes.Messages.BusinessErrors.Forbidden007);
        }

        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is not { } accountId)
        {
            return ApiResponse<CompanyUserSummary>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await companyRepository.RunWithAccountLockAsync(accountId, async () =>
        {
            if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) != accountId)
            {
                return ApiResponse<CompanyUserSummary>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await CanManageSecurityAsync(companyId, currentUser, cancellationToken))
            {
                return ApiResponse<CompanyUserSummary>.Forbidden(MessageWithoutUserPermission, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var access = await securityRepository.AccessAsync(companyId, userPublicId, cancellationToken);
            if (access is null)
            {
                return ApiResponse<CompanyUserSummary>.NotFound(AppResponseMessages.BusinessErrors.NotFound016, AppResponseCodes.Messages.BusinessErrors.NotFound016);
            }

            var role = await securityRepository.RoleAsync(accountId, data.PublicIdRole, cancellationToken);
            if (role is null)
            {
                return ApiResponse<CompanyUserSummary>.Invalid("role", AppResponseMessages.BusinessErrors.Validation069, AppResponseCodes.Messages.BusinessErrors.Validation069);
            }

            var leavesAdminBe = access.Role.IsAdmin && access.Active && (!role.IsAdmin || !data.Active);
            if (leavesAdminBe && !await RemainsOtherAdminAsync(companyId, access.Id, cancellationToken))
            {
                return ApiResponse<CompanyUserSummary>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden008, AppResponseCodes.Messages.BusinessErrors.Forbidden008);
            }

            access.Role = role;
            access.RoleId = role.Id;
            access.Active = data.Active;
            await securityRepository.SaveChangesAsync(cancellationToken);
            await audit.RegisterOperationAsync(AuditActions.UpdatedAccessUser, companyId, nameof(CompanyUser), userPublicId.ToString(), new { access.User?.Email, Role = role.Name, data.Active }, cancellationToken);

            return ApiResponse<CompanyUserSummary>.Ok(Map(access, currentUser), AppResponseMessages.EndpointOperations.SecurityUpdateAccess, AppResponseCodes.Messages.EndpointOperations.SecurityUpdateAccess);
        }, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="currentUser">Valor de entrada 'currentUser'.</param>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<bool>> RemoveAccessAsync(int companyId, Guid currentUser, Guid userPublicId, CancellationToken cancellationToken = default)
    {
        if (userPublicId == currentUser)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden009, AppResponseCodes.Messages.BusinessErrors.Forbidden009);
        }

        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is not { } accountId)
        {
            return ApiResponse<bool>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        return await companyRepository.RunWithAccountLockAsync(accountId, async () =>
        {
            if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) != accountId)
            {
                return ApiResponse<bool>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await CanManageSecurityAsync(companyId, currentUser, cancellationToken))
            {
                return ApiResponse<bool>.Forbidden(MessageWithoutUserPermission, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var access = await securityRepository.AccessAsync(companyId, userPublicId, cancellationToken);
            if (access is null)
            {
                return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound016, AppResponseCodes.Messages.BusinessErrors.NotFound016);
            }

            if (access.Role.IsAdmin && access.Active && !await RemainsOtherAdminAsync(companyId, access.Id, cancellationToken))
            {
                return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden008, AppResponseCodes.Messages.BusinessErrors.Forbidden008);
            }

            // Baja lógica: deja de ver la empresa (selector, panel, reportes) pero se conserva el historial.
            var now = clock.GetUtcNow().UtcDateTime;
            access.Active = false;
            access.VoidedAt = now;
            await securityRepository.SaveChangesAsync(cancellationToken);
            await AuditCompanyAsync(companyId, currentUser, AuditActions.WithdrawnCompanyAccess, access.User, now, cancellationToken);

            return ApiResponse<bool>.Ok(true);
        }, cancellationToken);
    }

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
    public async Task<ApiResponse<ResetAccess>> ResetAccessAsync(int companyId, Guid currentUser, Guid userPublicId, CancellationToken cancellationToken = default)
    {
        if (userPublicId == currentUser)
        {
            return ApiResponse<ResetAccess>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden010, AppResponseCodes.Messages.BusinessErrors.Forbidden010);
        }

        if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) is not { } accountId)
        {
            return ApiResponse<ResetAccess>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
        }

        AppUser notifiedUser = null;
        var now = clock.GetUtcNow().UtcDateTime;
        var result = await companyRepository.RunWithAccountLockAsync(accountId, async () =>
        {
            if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) != accountId)
            {
                return ApiResponse<ResetAccess>.NotFound(FoundNotCompany, AppResponseCodes.Messages.ControllerValidation.Message003);
            }

            if (!await CanManageSecurityAsync(companyId, currentUser, cancellationToken))
            {
                return ApiResponse<ResetAccess>.Forbidden(MessageWithoutUserPermission, AppResponseCodes.Messages.SharedErrors.UserAdministrationDenied);
            }

            var access = await securityRepository.AccessAsync(companyId, userPublicId, cancellationToken);
            if (access is null)
            {
                return ApiResponse<ResetAccess>.NotFound(AppResponseMessages.BusinessErrors.NotFound016, AppResponseCodes.Messages.BusinessErrors.NotFound016);
            }

            if (!(await securityRepository.ManageableAsync(accountId, [access.UserId], cancellationToken)).Contains(access.UserId))
            {
                return ApiResponse<ResetAccess>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden011, AppResponseCodes.Messages.BusinessErrors.Forbidden011);
            }

            var user = access.User;
            var temporaryPassword = TemporaryPasswords.Generate();
            var verificationHad = user.MfaEnabled;
            AccountSupportService.Reset(user, hasher.Generate(temporaryPassword));
            await accountSecurityRepository.DeleteRecoveryCodesAsync(user.Id, cancellationToken);
            await accountSecurityRepository.InvalidateChallengesAsync(user.Id, now, cancellationToken);
            await accountSecurityRepository.InvalidateCodesAsync(user.Id, VerificationCodePurpose.PasswordRecovery, now, cancellationToken);
            await userRepository.RevokeTokensAsync(user.Id, now, RevocationReason.PasswordChange, cancellationToken: cancellationToken);
            await securityRepository.SaveChangesAsync(cancellationToken);
            await AuditCompanyAsync(companyId, currentUser, AuditActions.ResetCompanyAccess, user, now, cancellationToken);
            notifiedUser = user;

            return ApiResponse<ResetAccess>.Ok(new ResetAccess(temporaryPassword, verificationHad), AppResponseMessages.EndpointOperations.SecurityResetAccess, AppResponseCodes.Messages.EndpointOperations.SecurityResetAccess);
        }, cancellationToken);

        if (notifiedUser is not null)
        {
            await notices.NotifyAsync(notifiedUser, SecurityNoticeType.ResetAccess, now, cancellationToken);
        }

        return result;
    }

    /// <summary>Comprueba el acceso y permiso vigentes antes de modificar usuarios de la empresa.</summary>
    private async Task<bool> CanManageSecurityAsync(int companyId, Guid userId, CancellationToken cancellationToken)
    {
        var actor = await userRepository.GetByPublicIdAsync(userId, cancellationToken);
        var access = actor is null ? null : await userRepository.GetAccessAsync(actor.Id, companyId, cancellationToken);

        return access is not null && access.Permissions.Contains(Permissions.SecurityManage, StringComparer.Ordinal);
    }

    /// <summary>Registra en la auditoría de la empresa quién hizo el cambio y a quién se aplicó.</summary>
    private async Task AuditCompanyAsync(int companyId, Guid currentUser, string action, AppUser affected, DateTime now, CancellationToken cancellationToken)
    {
        var actor = await userRepository.GetByPublicIdAsync(currentUser, cancellationToken);
        await audit.RegisterAsync(new AuditLog
        {
            AccountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken),
            CompanyId = companyId,
            UserId = actor?.Id,
            Action = action,
            Entity = nameof(AppUser),
            EntityId = affected.PublicId.ToString(),
            Date = now
        }, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="accessId">Valor de entrada 'accessId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<bool> RemainsOtherAdminAsync(int companyId, int accessId, CancellationToken cancellationToken)
    {
        return (await securityRepository.AccessesAsync(companyId, cancellationToken)).Any(a => a.Id != accessId && a.Active && a.Role.IsAdmin && a.User.Active);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="codes">Códigos de todos los permisos de empresa.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (string Name, string Description, List<string> Permissions, ValidationErrors Errors) ValidateRole(AccessRoleData data, IReadOnlyList<string> codes)
    {
        var errors = new ValidationErrors();
        var name = TextHelper.Clean(data.Name);
        var description = TextHelper.Clean(data.Description);
        if (name is null)
        {
            errors.SetError("name", AppResponseMessages.BusinessErrors.Validation070, AppResponseCodes.Messages.BusinessErrors.Validation070);
        }
        else
        {
            if (name.Length > 60)
            {
                errors.SetError("name", AppResponseMessages.BusinessErrors.Validation071, AppResponseCodes.Messages.BusinessErrors.Validation071);
            }
        }
        if (description is { Length: > 200 })
        {
            errors.SetError("description", AppResponseMessages.BusinessErrors.Validation030, AppResponseCodes.Messages.BusinessErrors.Validation030);
        }

        var permissions = (data.Permissions ?? []).Distinct(StringComparer.Ordinal).ToList();
        if (permissions.Count == 0)
        {
            errors.SetError("permissions", AppResponseMessages.BusinessErrors.Validation072, AppResponseCodes.Messages.BusinessErrors.Validation072);
        }
        else
        {
            if (permissions.FirstOrDefault(p => !codes.Contains(p, StringComparer.Ordinal)) is { } unknown)
            {
                errors.SetError("permissions", AppResponseMessages.Dynamic.PermissionNotFound(unknown), AppResponseCodes.Messages.Dynamic.PermissionNotFound);
            }
        }

        return (name, description, permissions, errors);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="p">Valor de entrada 'p'.</param>
    /// <param name="userRepository">Valor de entrada 'userRepository'.</param>
    /// <param name="codes">Códigos de todos los permisos de empresa, en orden.</param>
    /// <returns>El resultado de la operación.</returns>
    private static RoleDetail Map(Role p, int userRepository, IReadOnlyList<string> codes)
    {
        return new(
        p.PublicId, p.Name, p.Description, p.IsAdmin, p.IsPredefined,
        p.IsAdmin ? codes : [.. codes.Where(c => p.Permissions.Any(x => x.Permission == c))],
        userRepository);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="a">Valor de entrada 'a'.</param>
    /// <param name="currentUser">Valor de entrada 'currentUser'.</param>
    /// <param name="manageable">Indica si el usuario actual puede administrar el acceso.</param>
    /// <returns>El resultado de la operación.</returns>
    private static CompanyUserSummary Map(CompanyUser a, Guid currentUser, bool manageable = false)
    {
        var isYou = a.User.PublicId == currentUser;
        return new(
        a.User.PublicId, a.User.Names, a.User.PaternalSurname, a.User.MaternalSurname, a.User.Email,
        new RoleSummary(a.Role.PublicId, a.Role.Name), a.Active && a.User.Active, a.User.LastAccess,
        a.User.MustChangePassword, isYou, manageable && !isYou);
    }
}