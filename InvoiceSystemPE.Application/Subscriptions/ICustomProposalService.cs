using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Publica y acepta propuestas sin modificar suscripciones ni generar cobros.</summary>
public interface ICustomProposalService
{
    /// <summary>Publica una propuesta inmutable para la solicitud indicada.</summary>
    Task<ApiResponse<CustomProposalDetail>> ProposeAsync(Guid operatorId, Guid requestId, CustomProposalInput input, CancellationToken cancellationToken = default);

    /// <summary>Consulta la propuesta de una solicitud perteneciente a la cuenta.</summary>
    Task<ApiResponse<CustomProposalDetail>> GetAsync(int companyId, Guid userId, Guid requestId, CancellationToken cancellationToken = default);

    /// <summary>Lista versiones anteriores y vigentes de una solicitud de la cuenta.</summary>
    Task<ApiResponse<IReadOnlyList<CustomProposalDetail>>> HistoryAsync(int companyId, Guid userId, Guid requestId, int beforeVersion, int limit, CancellationToken cancellationToken = default);

    /// <summary>Acepta una propuesta vigente sin contratar ni iniciar un pago.</summary>
    Task<ApiResponse<CustomProposalDetail>> AcceptAsync(int companyId, Guid userId, Guid proposalId, bool accepts, CancellationToken cancellationToken = default);

    /// <summary>Crea una orden desde una propuesta aceptada, sin activar la suscripción.</summary>
    Task<ApiResponse<SubscriptionOrderDetail>> CreateOrderAsync(int companyId, Guid userId, Guid proposalId, Guid idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>Crea una orden inmediata tras confirmar y recalcular la cotización.</summary>
    Task<ApiResponse<SubscriptionOrderDetail>> CreateImmediateOrderAsync(int companyId, Guid userId, CustomImmediateOrderInput input, CancellationToken cancellationToken = default);

    /// <summary>Aplica una propuesta gratuita aceptada sin crear un pago.</summary>
    Task<ApiResponse<bool>> ApplyFreeAsync(int companyId, Guid userId, Guid orderId, bool accepts, CancellationToken cancellationToken = default);
}