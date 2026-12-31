using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Validation;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Companies;

/// <summary>
/// Casos de uso de las empresas de una cuenta: registro, datos, configuración inicial y selección de la empresa activa.
/// </summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class CompanyService(ICompanyRepository companyRepository, IUserRepository userRepository, IUbigeoRepository ubigeos, ISubscriptionService subscriptions, IDocumentQuery documentQuery, TimeProvider clock, TestOptions testOptions, ISubscriptionRepository subscriptionRepository, ISecurityRepository securityRepository, IPermissionCatalogRepository permissionCatalog, IAuditLog audit) : ICompanyService
{

    /// <summary>Consulta un RUC en el padrón de SUNAT para autocompletar el registro de la empresa.</summary>
    /// <param name="ruc">RUC de 11 dígitos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los datos del RUC.</returns>
    public async Task<ApiResponse<CompanyRucQuery>> QueryRucAsync(string ruc, CancellationToken cancellationToken = default)
    {
        var clean = (ruc ?? string.Empty).Trim();
        if (!Ruc.IsValid(clean))
        {
            return ApiResponse<CompanyRucQuery>.Invalid("ruc", AppResponseMessages.BusinessErrors.Validation045, AppResponseCodes.Messages.BusinessErrors.Validation045);
        }

        var data = await documentQuery.QueryAsync("6", clean, cancellationToken);
        if (data is null)
        {
            return ApiResponse<CompanyRucQuery>.NotFound(AppResponseMessages.BusinessErrors.NotFound007, AppResponseCodes.Messages.BusinessErrors.NotFound007);
        }

        // Solo una zona de tipo urbanización se guarda como urbanización de la empresa.
        var neighborhood = data.ZoneCode?.Equals("URB.", StringComparison.OrdinalIgnoreCase) == true ? data.ZoneType : null;

        return ApiResponse<CompanyRucQuery>.Ok(new CompanyRucQuery(clean, data.Name, data.Address, neighborhood,
            data.Ubigeo, data.District, data.Province, data.Department, data.Status, data.Condition), AppResponseMessages.Operations.DocumentQueried, AppResponseCodes.Messages.Operations.DocumentQueried);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public async Task<ApiResponse<CompanyDetail>> RegisterAsync(Guid userPublicId, CompanyData data, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var ruc = (data.Ruc ?? string.Empty).Trim();
        var errors = new ValidationErrors();
        if (!Ruc.IsValid(ruc))
        {
            errors.AddError("ruc", ruc.Length == 11 ? AppResponseMessages.CompanyValidation.InvalidRucChecksum : AppResponseMessages.CompanyValidation.InvalidRucLength,
                ruc.Length == 11 ? AppResponseCodes.Messages.CompanyValidation.InvalidRucChecksum : AppResponseCodes.Messages.CompanyValidation.InvalidRucLength);
        }

        var (ubigeo, errorData) = await ValidateAsync(data, cancellationToken);
        foreach (var (field, message) in errorData)
        {
            errors.AddError(field, message, errorData.MessageCodes.TryGetValue(field, out var codes) ? codes.FirstOrDefault() : null);
        }

        if (errors.Count > 0)
        {
            return ApiResponse<CompanyDetail>.Invalid(errors);
        }

        var user = await userRepository.GetByPublicIdAsync(userPublicId, cancellationToken);
        if (user is null)
        {
            return ApiResponse<CompanyDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound008, AppResponseCodes.Messages.BusinessErrors.NotFound008);
        }

        // Las personas invitadas pueden crear una cuenta propia con la misma prueba que el registro.
        var account = await companyRepository.GetOwnAccountAsync(user.Id, cancellationToken);
        account ??= await userRepository.RunWithLockAsync(user, async () =>
        {
            if (!user.Active)
            {
                return null;
            }

            var existing = await companyRepository.GetOwnAccountAsync(user.Id, cancellationToken);
            if (existing is not null)
            {
                return existing;
            }

            var newItem = await TestAccount.CreateAsync(user, testOptions, subscriptionRepository, await permissionCatalog.GetRoleTemplatesAsync(user.LanguageCode, cancellationToken), clock, cancellationToken);
            companyRepository.AddAccount(newItem, new AccountUser { User = user, UserId = user.Id, IsOwner = true });
            await companyRepository.SaveChangesAsync(cancellationToken);
            return newItem;
        }, cancellationToken);

        if (account is null || !account.Active || !user.Active)
        {
            return ApiResponse<CompanyDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden001, AppResponseCodes.Messages.BusinessErrors.Forbidden001);
        }

        async Task<ApiResponse<CompanyDetail>> RegisterCompanyAsync()
        {
            if (!await companyRepository.ActiveOwnAccountAsync(account.Id, user.Id, cancellationToken))
            {
                return ApiResponse<CompanyDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden001, AppResponseCodes.Messages.BusinessErrors.Forbidden001);
            }

            if (account.Id != 0 && await companyRepository.ExistsRucInAccountAsync(account.Id, ruc, cancellationToken))
            {
                return ApiResponse<CompanyDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict016, AppResponseCodes.Messages.BusinessErrors.Conflict016);
            }

            if (account.Id != 0)
            {
                var allowed = await subscriptions.CanCreateCompanyAsync(account.Id, cancellationToken);
                if (!allowed.Status)
                {
                    return ApiResponse<CompanyDetail>.Forbidden(allowed.Message, allowed.MessageCode);
                }
            }

            PredefinedRoles.Complete(account, await permissionCatalog.GetRoleTemplatesAsync(user.LanguageCode, cancellationToken));
            var admin = account.Roles.First(p => p.IsAdmin && p.IsPredefined);

            var company = new Company { Account = account, Ruc = ruc };
            Apply(company, data, ubigeo);
            companyRepository.Add(company, new CompanyUser
            {
                User = user,
                UserId = user.Id,
                Role = admin,
                LastUsedAt = clock.GetUtcNow().UtcDateTime
            });
            await companyRepository.SaveChangesAsync(cancellationToken);
            await audit.RegisterAsync(new Domain.Entities.AuditLog
            {
                Action = AuditActions.RegisteredCompany,
                AccountId = company.AccountId,
                CompanyId = company.Id,
                UserId = user.Id,
                Entity = nameof(Company),
                EntityId = company.PublicId.ToString(),
                Detail = System.Text.Json.JsonSerializer.Serialize(new { company.Ruc })
            }, cancellationToken);

            return ApiResponse<CompanyDetail>.Ok(Map(company), AppResponseMessages.Operations.CompanyCreated, AppResponseCodes.Messages.Operations.CompanyCreated);
        }

        return await companyRepository.RunWithAccountLockAsync(account.Id, RegisterCompanyAsync, cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CompanyDetail>> GetAsync(int companyId, CancellationToken cancellationToken = default)
    {
        if (companyId == 0)
        {
            return ApiResponse<CompanyDetail>.Forbidden(AppResponseMessages.Error.CompanyRequired, AppResponseCodes.Messages.Error.CompanyRequired);
        }

        var company = await companyRepository.GetAsync(companyId, cancellationToken);

        return company is null ? ApiResponse<CompanyDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound009, AppResponseCodes.Messages.BusinessErrors.NotFound009) : ApiResponse<CompanyDetail>.Ok(Map(company), AppResponseMessages.Operations.CompanyRetrieved, AppResponseCodes.Messages.Operations.CompanyRetrieved);
    }

    /// <summary>
    /// Actualiza la información solicitada.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<CompanyDetail>> UpdateAsync(int companyId, CompanyData data, CancellationToken cancellationToken = default)
    {
        var (ubigeo, errors) = await ValidateAsync(data, cancellationToken);
        if (errors.Count > 0)
        {
            return ApiResponse<CompanyDetail>.Invalid(errors);
        }

        var company = await companyRepository.GetAsync(companyId, cancellationToken);
        if (company is null)
        {
            return ApiResponse<CompanyDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound009, AppResponseCodes.Messages.BusinessErrors.NotFound009);
        }

        Apply(company, data, ubigeo);
        await companyRepository.SaveChangesAsync(cancellationToken);
        await audit.RegisterOperationAsync(AuditActions.UpdatedCompany, company.Id, nameof(Company), company.PublicId.ToString(), new { company.Ruc }, cancellationToken);

        return ApiResponse<CompanyDetail>.Ok(Map(company), AppResponseMessages.Operations.CompanyUpdated, AppResponseCodes.Messages.Operations.CompanyUpdated);
    }

    /// <summary>Da de baja el propio acceso sin eliminar los documentos históricos de la empresa.</summary>
    public async Task<ApiResponse<bool>> ExitAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken = default)
    {
        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        if (accountId is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound010, AppResponseCodes.Messages.BusinessErrors.NotFound010);
        }

        return await companyRepository.RunWithAccountLockAsync(accountId.Value, async () =>
        {
            if (await securityRepository.CompanyAccountAsync(companyId, cancellationToken) != accountId)
            {
                return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound010, AppResponseCodes.Messages.BusinessErrors.NotFound010);
            }

            var access = await companyRepository.GetAccessAsync(companyId, userPublicId, cancellationToken);
            if (access is null)
            {
                return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound010, AppResponseCodes.Messages.BusinessErrors.NotFound010);
            }

            if (access.Role.IsAdmin && await companyRepository.CountActiveAdminsAsync(companyId, cancellationToken) <= 1)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict017, AppResponseCodes.Messages.BusinessErrors.Conflict017);
            }

            access.Active = false;
            access.VoidedAt = clock.GetUtcNow().UtcDateTime;
            await companyRepository.SaveChangesAsync(cancellationToken);
            await audit.RegisterOperationAsync(AuditActions.AbandonedCompany, companyId, nameof(CompanyUser), userPublicId.ToString(), null, cancellationToken);

            return ApiResponse<bool>.Ok(true);
        }, cancellationToken);
    }

    /// <summary>Desactiva globalmente una empresa. Solo la persona propietaria de la cuenta puede hacerlo.</summary>
    public async Task<ApiResponse<bool>> DeactivateAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken = default)
    {
        if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden002, AppResponseCodes.Messages.BusinessErrors.Forbidden002);
        }

        return await companyRepository.DeactivateWithAuditAsync(companyId, userPublicId, clock.GetUtcNow().UtcDateTime, cancellationToken)
            ? ApiResponse<bool>.Ok(true)
            : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict018, AppResponseCodes.Messages.BusinessErrors.Conflict018);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<(Ubigeo Ubigeo, ValidationErrors Errors)> ValidateAsync(CompanyData data, CancellationToken cancellationToken)
    {
        var errors = new ValidationErrors();
        Required(errors, "legalName", data.LegalName, 200, AppResponseMessages.CompanyAndVoucher.RequiredLegalName, AppResponseCodes.Messages.CompanyAndVoucher.RequiredLegalName);
        Optional(errors, "tradeName", data.TradeName, 200);
        Required(errors, "address", data.Address, 250, AppResponseMessages.CompanyAndVoucher.RequiredAddress, AppResponseCodes.Messages.CompanyAndVoucher.RequiredAddress);
        Optional(errors, "neighborhood", data.Neighborhood, 100);

        var email = TextHelper.Clean(data.Email);
        if (email is not null && !AccountRules.IsValidEmail(email.ToLowerInvariant()))
        {
            errors.AddError("email", AppResponseMessages.BusinessErrors.Validation046, AppResponseCodes.Messages.BusinessErrors.Validation046);
        }

        var phone = TextHelper.Clean(data.Phone);
        if (phone is not null && !TextHelper.IsValidPhone(phone))
        {
            errors.AddError("phone", AppResponseMessages.BusinessErrors.Validation047, AppResponseCodes.Messages.BusinessErrors.Validation047);
        }

        var account = TextHelper.Clean(data.DetractionAccount);
        if (account is not null && !ValidDetractionAccount(account))
        {
            errors.AddError("detractionAccount", AppResponseMessages.BusinessErrors.Validation048, AppResponseCodes.Messages.BusinessErrors.Validation048);
        }

        var code = (data.Ubigeo ?? string.Empty).Trim();
        var ubigeo = code.Length == 6 ? await ubigeos.GetAsync(code, cancellationToken) : null;
        if (ubigeo is null)
        {
            errors.AddError("ubigeo", AppResponseMessages.BusinessErrors.Validation049, AppResponseCodes.Messages.BusinessErrors.Validation049);
        }

        return (ubigeo, errors);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="errors">Valor de entrada 'errors'.</param>
    /// <param name="field">Valor de entrada 'field'.</param>
    /// <param name="value">Valor de entrada 'value'.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="message">Valor de entrada 'message'.</param>
    /// <param name="messageCode">Código trazable del mensaje requerido.</param>
    private static void Required(ValidationErrors errors, string field, string value, int max, string message, string messageCode)
    {
        var clean = TextHelper.Clean(value);
        if (clean is null)
        {
            errors.AddError(field, message, messageCode);
        }
        else
        {
            if (clean.Length > max)
            {
                errors.AddError(field, AppResponseMessages.Dynamic.MaximumCharacters(max), AppResponseCodes.Messages.Dynamic.MaximumCharacters);
            }
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="errors">Valor de entrada 'errors'.</param>
    /// <param name="field">Valor de entrada 'field'.</param>
    /// <param name="value">Valor de entrada 'value'.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    private static void Optional(ValidationErrors errors, string field, string value, int max)
    {
        if (TextHelper.Clean(value) is { Length: var longValue } && longValue > max)
        {
            errors.AddError(field, AppResponseMessages.Dynamic.MaximumCharacters(max), AppResponseCodes.Messages.Dynamic.MaximumCharacters);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="ubigeo">Valor de entrada 'ubigeo'.</param>
    private static void Apply(Company company, CompanyData data, Ubigeo ubigeo)
    {
        company.LegalName = TextHelper.Clean(data.LegalName);
        company.TradeName = TextHelper.Clean(data.TradeName);
        company.Address = TextHelper.Clean(data.Address);
        company.Neighborhood = TextHelper.Clean(data.Neighborhood);
        company.Ubigeo = ubigeo.Code;
        company.Department = ubigeo.Department;
        company.Province = ubigeo.Province;
        company.District = ubigeo.District;
        company.Email = TextHelper.Clean(data.Email)?.ToLowerInvariant();
        company.Phone = TextHelper.Clean(data.Phone);
        company.DetractionAccount = TextHelper.Clean(data.DetractionAccount);
    }

    /// <summary>
    /// Indica si el número de la cuenta de detracciones tiene un formato admitido (números y guiones, hasta 30).
    /// </summary>
    /// <param name="account">Número de cuenta sin espacios al inicio ni al final.</param>
    /// <returns>True si es válido.</returns>
    private static bool ValidDetractionAccount(string account)
    {
        return account.Length is >= 5 and <= 30 && char.IsAsciiDigit(account[0]) && account.All(c => char.IsAsciiDigit(c) || c == '-');
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="e">Valor de entrada 'e'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static CompanyDetail Map(Company e)
    {
        return new(
        e.PublicId, e.Ruc, e.LegalName, e.TradeName, e.Address, e.Neighborhood, e.Ubigeo,
        e.Department, e.Province, e.District, e.Email, e.Phone, e.Environment.ToString(), e.CompleteSettings, e.DetractionAccount);
    }
}