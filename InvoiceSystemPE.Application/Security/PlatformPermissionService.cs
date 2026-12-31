using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Security;

/// <summary>Aplica validaciones antes de modificar asignaciones de plataforma.</summary>
public sealed class PlatformPermissionService(IPlatformPermissionRepository platformPermissionRepository, TimeProvider clock) : IPlatformPermissionService
{
    private static readonly HashSet<string> AllowedCodes =
    [
        with(StringComparer.Ordinal),
        PlatformPermissions.PaymentsQuery,
        PlatformPermissions.PaymentsResolve,
        PlatformPermissions.PaymentsConfigure,
        PlatformPermissions.PermissionsManage,
        PlatformPermissions.AuditQuery
    ];

    /// <summary>Consulta los permisos vigentes de un usuario.</summary>
    public async Task<ApiResponse<IReadOnlyList<string>>> ListAsync(Guid userPublicId, CancellationToken cancellationToken = default)
    {
        var result = await platformPermissionRepository.ListCurrentAsync(userPublicId, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return ApiResponse<IReadOnlyList<string>>.Ok(result, AppResponseMessages.EndpointOperations.PlatformPermissionsList, AppResponseCodes.Messages.EndpointOperations.PlatformPermissionsList);
    }

    /// <summary>Busca a una persona por su correo exacto para administrar sus permisos.</summary>
    public async Task<ApiResponse<PlatformPermissionUser>> SearchAsync(Guid actorId, PlatformUserSearchRequest request, CancellationToken cancellationToken = default)
    {
        var email = AccountRules.NormalizeEmail(request?.Email);
        var at = email.IndexOf('@');
        if (actorId == Guid.Empty || email.Length > 254 || at < 1 || at == email.Length - 1 || email.Any(char.IsWhiteSpace))
        {
            return ApiResponse<PlatformPermissionUser>.Invalid("email", AppResponseMessages.BusinessErrors.Validation003, AppResponseCodes.Messages.BusinessErrors.Validation003);
        }

        var user = await platformPermissionRepository.SearchByEmailAsync(actorId, email, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return user is null
            ? ApiResponse<PlatformPermissionUser>.NotFound(AppResponseMessages.BusinessErrors.NotFound041, AppResponseCodes.Messages.BusinessErrors.NotFound041)
            : ApiResponse<PlatformPermissionUser>.Ok(user, AppResponseMessages.EndpointOperations.PlatformPermissionsSearch, AppResponseCodes.Messages.EndpointOperations.PlatformPermissionsSearch);
    }

    /// <summary>Lista a las personas con permisos de plataforma vigentes.</summary>
    public async Task<ApiResponse<IReadOnlyList<PlatformPermissionUser>>> ListAssignedAsync(CancellationToken cancellationToken = default)
    {
        var assigned = await platformPermissionRepository.ListAssignedAsync(clock.GetUtcNow().UtcDateTime, cancellationToken);
        return ApiResponse<IReadOnlyList<PlatformPermissionUser>>.Ok(assigned, AppResponseMessages.EndpointOperations.PlatformPermissionsListAssigned, AppResponseCodes.Messages.EndpointOperations.PlatformPermissionsListAssigned);
    }

    /// <summary>Consulta los permisos propios sin revelar datos de otros usuarios.</summary>
    public async Task<ApiResponse<IReadOnlyList<string>>> ListOwnAsync(Guid? userPublicId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> result = userPublicId is null ? [] : await platformPermissionRepository.ListCurrentAsync(userPublicId.Value, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return ApiResponse<IReadOnlyList<string>>.Ok(result, AppResponseMessages.EndpointOperations.PlatformAccessList, AppResponseCodes.Messages.EndpointOperations.PlatformAccessList);
    }

    /// <summary>Inicializa una única vez el primer administrador desde el servidor.</summary>
    public async Task<ApiResponse<bool>> InitializeAsync(Guid userPublicId, string ticket, string operatorName, CancellationToken cancellationToken = default)
    {
        ticket = ticket?.Trim();
        operatorName = operatorName?.Trim();
        if (userPublicId == Guid.Empty || !ValidText(ticket, 80) || !ValidText(operatorName, 100))
        {
            return ApiResponse<bool>.Invalid("request", AppResponseMessages.BusinessErrors.Validation066, AppResponseCodes.Messages.BusinessErrors.Validation066);
        }

        var created = await platformPermissionRepository.InitializeAsync(userPublicId, ticket, operatorName, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return created ? ApiResponse<bool>.Ok(true) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict024, AppResponseCodes.Messages.BusinessErrors.Conflict024);
    }

    /// <summary>Asigna o revoca un permiso para otro usuario.</summary>
    public async Task<ApiResponse<bool>> ChangeAsync(Guid actorId, Guid userPublicId, PlatformPermissionRequest request, CancellationToken cancellationToken = default)
    {
        var code = request?.Code?.Trim();
        var reason = request?.Reason?.Trim();
        var now = clock.GetUtcNow().UtcDateTime;
        if (actorId == Guid.Empty || userPublicId == Guid.Empty || actorId == userPublicId || request?.Active is null || !AllowedCodes.Contains(code ?? string.Empty)
            || !ValidText(reason, 500) || request.ExpiresAt is { Kind: not DateTimeKind.Utc } || request.Active == true && request.ExpiresAt <= now)
        {
            return ApiResponse<bool>.Invalid("permission", AppResponseMessages.BusinessErrors.Validation067, AppResponseCodes.Messages.BusinessErrors.Validation067);
        }

        var updated = await platformPermissionRepository.ChangeAsync(actorId, userPublicId, code, request.Active.Value, request.ExpiresAt, reason, now, cancellationToken);
        return updated ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformPermissionsChange, AppResponseCodes.Messages.EndpointOperations.PlatformPermissionsChange) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict025, AppResponseCodes.Messages.BusinessErrors.Conflict025);
    }

    private static bool ValidText(string text, int max)
    {
        return !string.IsNullOrWhiteSpace(text) && text.Length <= max && !text.Any(char.IsControl);
    }
}