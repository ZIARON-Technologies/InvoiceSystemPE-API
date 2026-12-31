using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Reserva y actualiza referencias de tarjetas sin almacenar datos sensibles en claro.</summary>
public interface IPaymentCardRepository
{
    /// <summary>Reserva una clave por cuenta antes de llamar a la pasarela.</summary>
    Task<(PaymentCard Card, bool Created)> ReserveAsync(PaymentCard card, CancellationToken cancellationToken = default);

    /// <summary>Conserva cifrada la referencia de cliente antes de crear la tarjeta.</summary>
    Task<bool> SaveCustomerAsync(long id, string protectedCustomer, CancellationToken cancellationToken = default);

    /// <summary>Activa la referencia confirmada si la reserva sigue pendiente.</summary>
    Task<bool> ActivateAsync(long id, string protectedCard, string brand, string lastFour, CancellationToken cancellationToken = default);

    /// <summary>Marca el resultado incierto para impedir nuevos intentos automáticos.</summary>
    Task MarkUnknownAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Lista únicamente las tarjetas de la cuenta indicada.</summary>
    Task<IReadOnlyList<PaymentCard>> ListAsync(int accountId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene únicamente la evidencia de aceptación de una tarjeta de la cuenta.</summary>
    Task<PaymentCard> GetTermsAsync(int accountId, Guid cardId, CancellationToken cancellationToken = default);

    /// <summary>Deshabilita localmente una tarjeta activa sin afirmar que el proveedor la eliminó.</summary>
    Task<bool> DisableAsync(int accountId, Guid cardId, DateTime date, CancellationToken cancellationToken = default);

    /// <summary>Reserva un único intento externo para una tarjeta localmente deshabilitada.</summary>
    Task<bool> ReserveDeletionAsync(int accountId, Guid cardId, DateTime date, CancellationToken cancellationToken = default);

    /// <summary>Registra la confirmación recibida y elimina la referencia de tarjeta almacenada.</summary>
    Task<bool> ConfirmDeletionAsync(int accountId, Guid cardId, DateTime date, CancellationToken cancellationToken = default);

    /// <summary>Obtiene un registro con resultado incierto para revisión interna.</summary>
    Task<PaymentCard> GetPendingAsync(Guid cardId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene una eliminación incierta con las referencias necesarias para consultar al proveedor.</summary>
    Task<PaymentCard> GetPendingDeletionAsync(Guid cardId, CancellationToken cancellationToken = default);

    /// <summary>Vincula una referencia verificada y registra la revisión de forma atómica.</summary>
#pragma warning disable S107
    Task<bool> ReconcileRecordAsync(Guid cardId, string protectedCustomer, string protectedCard, string brand, string lastFour, int operatorId, string reason, DateTime date, CancellationToken cancellationToken = default);
#pragma warning restore S107
}