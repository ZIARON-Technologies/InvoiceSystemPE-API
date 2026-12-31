using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Persistencia de solicitudes de contratación limitadas a la cuenta pagadora.</summary>
public interface ISubscriptionOrderRepository
{
    /// <summary>Obtiene una orden propia para actualizarla dentro del bloqueo de cuenta.</summary>
    Task<SubscriptionOrder> GetForUpdateAsync(int accountId, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Guarda la aceptación de la orden.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Busca una solicitud por la clave única de la cuenta.</summary>
    Task<SubscriptionOrder> SearchByIdempotencyKeyAsync(int accountId, Guid idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>Guarda una nueva orden o recupera la orden que ganó una creación concurrente.</summary>
    Task<SubscriptionOrder> CreateAsync(SubscriptionOrder order, CancellationToken cancellationToken = default);

    /// <summary>Consulta una página de órdenes y sus pagos exclusivamente para la cuenta indicada.</summary>
    Task<(IReadOnlyList<OrderWithPayment> Items, int Total)> ListAsync(int accountId, int pageNumber, int size, CancellationToken cancellationToken = default);
}