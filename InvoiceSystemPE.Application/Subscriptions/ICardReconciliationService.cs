using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Comprueba una tarjeta de prueba con el proveedor antes de asociarla a una cuenta.</summary>
public interface ICardReconciliationService
{
    /// <summary>Consulta una eliminación pendiente sin deducir la eliminación de una tarjeta inactiva o no encontrada.</summary>
    Task<ApiResponse<CardDeletionStatus>> QueryDeletionAsync(Guid operatorId, Guid cardId, string reason, CancellationToken cancellationToken = default);

    /// <summary>Consulta la tarjeta y solo concilia cuando pertenece al cliente cifrado original.</summary>
    Task<ApiResponse<bool>> ReconcileRecordAsync(Guid operatorId, Guid cardId, CardReconciliationRequest request, CancellationToken cancellationToken = default);
}