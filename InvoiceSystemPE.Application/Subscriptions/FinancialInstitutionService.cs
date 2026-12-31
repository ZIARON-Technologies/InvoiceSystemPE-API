using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Administra el catálogo financiero sin modificar códigos históricos.</summary>
public sealed class FinancialInstitutionService(IFinancialInstitutionRepository financialInstitutionRepository, IUserRepository userRepository, TimeProvider clock) : IFinancialInstitutionService
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<FinancialInstitutionDetail>>> ListAsync(CancellationToken cancellationToken = default)
    {
        var list = await financialInstitutionRepository.ListAsync(cancellationToken);
        return ApiResponse<IReadOnlyList<FinancialInstitutionDetail>>.Ok([.. list.Select(x => new FinancialInstitutionDetail(x.PublicId, x.Code, x.Name, x.Active))], AppResponseMessages.EndpointOperations.PlatformFinancialInstitutionsList, AppResponseCodes.Messages.EndpointOperations.PlatformFinancialInstitutionsList);
    }

    /// <summary>Agrega una entidad con código permanente y auditoría.</summary>
    public async Task<ApiResponse<FinancialInstitutionDetail>> CreateAsync(Guid operatorId, FinancialInstitutionRequest request, CancellationToken cancellationToken = default)
    {
        var code = request?.Code?.Trim().ToUpperInvariant();
        var name = request?.Name?.Trim();
        if (string.IsNullOrEmpty(code) || code.Length > 50 || code.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') || !ValidName(name))
        {
            return ApiResponse<FinancialInstitutionDetail>.Invalid("entity", AppResponseMessages.BusinessErrors.Validation094, AppResponseCodes.Messages.BusinessErrors.Validation094);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<FinancialInstitutionDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var existingItems = await financialInstitutionRepository.ListAsync(cancellationToken);
        if (existingItems.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return ApiResponse<FinancialInstitutionDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict100, AppResponseCodes.Messages.BusinessErrors.Conflict100);
        }

        var entity = new FinancialInstitution { Code = code, Name = name };
        var audit = new AuditLog { UserId = operatorName.Id, Action = "platform.entities.create", Entity = nameof(FinancialInstitution), EntityId = entity.PublicId.ToString(), Date = clock.GetUtcNow().UtcDateTime };
        if (!await financialInstitutionRepository.CreateAsync(entity, audit, cancellationToken))
        {
            return ApiResponse<FinancialInstitutionDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict101, AppResponseCodes.Messages.BusinessErrors.Conflict101);
        }

        return ApiResponse<FinancialInstitutionDetail>.Ok(new FinancialInstitutionDetail(entity.PublicId, entity.Code, entity.Name, entity.Active), AppResponseMessages.EndpointOperations.PlatformFinancialInstitutionsCreate, AppResponseCodes.Messages.EndpointOperations.PlatformFinancialInstitutionsCreate);
    }

    /// <summary>Actualiza una entidad existente sin modificar su código.</summary>
    public async Task<ApiResponse<bool>> UpdateAsync(Guid operatorId, Guid publicId, FinancialInstitutionUpdate request, CancellationToken cancellationToken = default)
    {
        var name = request?.Name?.Trim();
        if (publicId == Guid.Empty || !ValidName(name) || request.Active is null)
        {
            return ApiResponse<bool>.Invalid("name", AppResponseMessages.BusinessErrors.Validation095, AppResponseCodes.Messages.BusinessErrors.Validation095);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var existingItems = await financialInstitutionRepository.ListAsync(cancellationToken);
        if (!existingItems.Any(x => x.PublicId == publicId))
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound031, AppResponseCodes.Messages.BusinessErrors.NotFound031);
        }

        if (existingItems.Any(x => x.PublicId != publicId && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict102, AppResponseCodes.Messages.BusinessErrors.Conflict102);
        }

        var audit = new AuditLog { UserId = operatorName.Id, Action = "platform.entities.update", Entity = nameof(FinancialInstitution), EntityId = publicId.ToString(), Date = clock.GetUtcNow().UtcDateTime };
        var updated = await financialInstitutionRepository.UpdateAsync(publicId, name, request.Active.Value, audit, cancellationToken);

        return updated ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformFinancialInstitutionsUpdate, AppResponseCodes.Messages.EndpointOperations.PlatformFinancialInstitutionsUpdate) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict103, AppResponseCodes.Messages.BusinessErrors.Conflict103);
    }

    private static bool ValidName(string name)
    {
        return !string.IsNullOrWhiteSpace(name) && name.Length <= 150 && !name.Any(char.IsControl);
    }
}