using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Registra solicitudes comerciales sin modificar planes ni pagos.</summary>
public interface ICustomPlanRequestRepository
{
    /// <summary>Registra una solicitud idempotente para una cuenta activa.</summary>
    Task<CustomPlanRequest> RegisterAsync(CustomPlanRequest request, CancellationToken cancellationToken = default);

    /// <summary>Retira una solicitud de la cuenta si no tiene propuestas aceptadas.</summary>
    Task<bool> WithdrawAsync(int accountId, Guid requestId, Guid userId, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Cierra una solicitud sin propuestas aceptadas y registra la acción administrativa.</summary>
    Task<bool> CloseAsync(Guid requestId, Guid operatorId, string reason, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Publica una versión de propuesta y registra auditoría.</summary>
    Task<CustomPlanProposal> ProposeAsync(Guid requestId, CustomPlanProposal proposal, CancellationToken cancellationToken = default);

    /// <summary>Consulta una propuesta de la cuenta indicada.</summary>
    Task<CustomPlanProposal> GetProposalAsync(int accountId, Guid requestId, CancellationToken cancellationToken = default);

    /// <summary>Lista versiones de una propuesta de la cuenta mediante cursor de versión.</summary>
    Task<IReadOnlyList<CustomPlanProposal>> ProposalHistoryAsync(int accountId, Guid requestId, int beforeVersion, int limit, CancellationToken cancellationToken = default);

    /// <summary>Acepta una propuesta vigente para la cuenta propietaria.</summary>
    Task<CustomPlanProposal> AcceptProposalAsync(int accountId, Guid proposalId, Guid userId, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Registra una orden idempotente desde una propuesta aceptada de una cuenta en prueba.</summary>
    Task<SubscriptionOrder> CreateOrderAsync(int accountId, Guid proposalId, Guid userId, Guid idempotencyKey, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Crea una orden inmediata tras recalcular el desglose confirmado bajo bloqueo.</summary>
    Task<SubscriptionOrder> CreateImmediateOrderAsync(ImmediateCustomOrderRequest request, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Lista solicitudes de plataforma mediante cursor descendente.</summary>
    Task<IReadOnlyList<CustomPlanRequest>> ListPlatformAsync(long beforeOf, int limit, CancellationToken cancellationToken = default);

    /// <summary>Lista solicitudes de una cuenta mediante cursor descendente.</summary>
    Task<IReadOnlyList<CustomPlanRequest>> ListAsync(int accountId, long beforeOf, int limit, CancellationToken cancellationToken = default);
}