using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Registra y consulta las necesidades comerciales del titular de una cuenta.</summary>
public sealed class CustomPlanRequestService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, ICustomPlanRequestRepository customPlanRequestRepository, TimeProvider clock) : ICustomPlanRequestService
{
    /// <summary>Registra una solicitud idempotente sin contratar ni cobrar.</summary>
    public async Task<ApiResponse<CustomPlanRequestDetail>> RegisterAsync(int companyId, Guid userId, CustomPlanRequestInput input, CancellationToken cancellationToken = default)
    {
        if (input is null || input.IdempotencyKey == Guid.Empty || input.Companies <= 0 || input.Users <= 0 || input.MonthlyDocuments <= 0 || input.Detail?.Length > 1000 || input.Detail?.Any(char.IsControl) == true)
        {
            return ApiResponse<CustomPlanRequestDetail>.Invalid("request", AppResponseMessages.BusinessErrors.Validation125, AppResponseCodes.Messages.BusinessErrors.Validation125);
        }

        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<CustomPlanRequestDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden047, AppResponseCodes.Messages.BusinessErrors.Forbidden047);
        }

        var newItem = new CustomPlanRequest { AccountId = account.Value, RequestedBy = userId, IdempotencyKey = input.IdempotencyKey, Companies = input.Companies, Users = input.Users, MonthlyDocuments = input.MonthlyDocuments, RequiresApi = input.RequiresApi, Detail = input.Detail?.Trim(), RequestedAt = clock.GetUtcNow().UtcDateTime };
        var saved = await customPlanRequestRepository.RegisterAsync(newItem, cancellationToken);
        if (saved is null || saved.RequestedBy != userId || saved.Companies != newItem.Companies || saved.Users != newItem.Users || saved.MonthlyDocuments != newItem.MonthlyDocuments || saved.RequiresApi != newItem.RequiresApi || saved.Detail != newItem.Detail)
        {
            return ApiResponse<CustomPlanRequestDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict160, AppResponseCodes.Messages.BusinessErrors.Conflict160);
        }

        return ApiResponse<CustomPlanRequestDetail>.Ok(Map(saved), AppResponseMessages.EndpointOperations.RequestsCustomPlanRegister, AppResponseCodes.Messages.EndpointOperations.RequestsCustomPlanRegister);
    }

    /// <summary>Retira una solicitud sin propuesta aceptada.</summary>
    public async Task<ApiResponse<bool>> WithdrawAsync(int companyId, Guid userId, Guid requestId, CancellationToken cancellationToken = default)
    {
        if (requestId == Guid.Empty)
        {
            return ApiResponse<bool>.Invalid("request", AppResponseMessages.BusinessErrors.Validation088, AppResponseCodes.Messages.BusinessErrors.Validation088);
        }

        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden048, AppResponseCodes.Messages.BusinessErrors.Forbidden048);
        }

        var withdrawn = await customPlanRequestRepository.WithdrawAsync(account.Value, requestId, userId, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return withdrawn ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.RequestsCustomPlanWithdraw, AppResponseCodes.Messages.EndpointOperations.RequestsCustomPlanWithdraw) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict161, AppResponseCodes.Messages.BusinessErrors.Conflict161);
    }

    /// <summary>Consulta solicitudes de la cuenta por cursor.</summary>
    public async Task<ApiResponse<IReadOnlyList<CustomPlanRequestDetail>>> ListAsync(int companyId, Guid userId, long beforeOf, int limit, CancellationToken cancellationToken = default)
    {
        if (beforeOf < 0 || limit is < 1 or > 100)
        {
            return ApiResponse<IReadOnlyList<CustomPlanRequestDetail>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation124, AppResponseCodes.Messages.BusinessErrors.Validation124);
        }

        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<IReadOnlyList<CustomPlanRequestDetail>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden049, AppResponseCodes.Messages.BusinessErrors.Forbidden049);
        }

        var list = await customPlanRequestRepository.ListAsync(account.Value, beforeOf, limit, cancellationToken);
        return ApiResponse<IReadOnlyList<CustomPlanRequestDetail>>.Ok([.. list.Select(Map)], AppResponseMessages.EndpointOperations.RequestsCustomPlanList, AppResponseCodes.Messages.EndpointOperations.RequestsCustomPlanList);
    }

    private async Task<int?> OwnAccountAsync(int companyId, Guid userId, CancellationToken cancellationToken)
    {
        return await companyRepository.IsOwnerAsync(companyId, userId, cancellationToken) ? await securityRepository.CompanyAccountAsync(companyId, cancellationToken) : null;
    }

    private static CustomPlanRequestDetail Map(CustomPlanRequest x)
    {
        return new CustomPlanRequestDetail(x.PublicId, x.Id, x.Companies, x.Users, x.MonthlyDocuments, x.RequiresApi, x.Detail, x.RequestedAt, x.WithdrawnAt, x.ClosedAt, x.ClosingReason);
    }
}