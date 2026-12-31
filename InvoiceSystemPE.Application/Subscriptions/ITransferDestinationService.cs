using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Administra destinos bancarios sin eliminar registros históricos.</summary>
public interface ITransferDestinationService
{
    /// <summary>Lista destinos para un operador activo con MFA.</summary>
    Task<ApiResponse<IReadOnlyList<TransferDestinationDetail>>> ListAsync(Guid operatorId, CancellationToken cancellationToken = default);

    /// <summary>Registra un destino y audita al operador sin guardar el número de cuenta en la auditoría.</summary>
    Task<ApiResponse<TransferDestinationDetail>> CreateAsync(Guid operatorId, TransferDestinationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Desactiva un destino sin borrar el registro ni sus auditorías.</summary>
    Task<ApiResponse<bool>> DeactivateAsync(Guid operatorId, Guid destinationId, CancellationToken cancellationToken = default);
}