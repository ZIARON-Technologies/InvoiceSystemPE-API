using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Registra y consulta las necesidades comerciales del titular de una cuenta.</summary>
public interface ICustomPlanRequestService
{
    /// <summary>Registra una solicitud idempotente sin contratar ni cobrar.</summary>
    Task<ApiResponse<CustomPlanRequestDetail>> RegisterAsync(int companyId, Guid userId, CustomPlanRequestInput input, CancellationToken cancellationToken = default);

    /// <summary>Retira una solicitud sin propuesta aceptada.</summary>
    Task<ApiResponse<bool>> WithdrawAsync(int companyId, Guid userId, Guid requestId, CancellationToken cancellationToken = default);

    /// <summary>Consulta solicitudes de la cuenta por cursor.</summary>
    Task<ApiResponse<IReadOnlyList<CustomPlanRequestDetail>>> ListAsync(int companyId, Guid userId, long beforeOf, int limit, CancellationToken cancellationToken = default);
}