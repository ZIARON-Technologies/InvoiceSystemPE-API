using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Reserva y actualiza intentos de pago sin duplicar una orden externa.</summary>
public interface IPaymentAttemptRepository
{
    /// <summary>Consulta una orden únicamente dentro de la cuenta indicada.</summary>
    Task<SubscriptionOrder> GetOrderAsync(int accountId, Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>Consulta el intento existente de una orden.</summary>
    Task<PaymentAttempt> GetAsync(long orderId, CancellationToken cancellationToken = default);

    /// <summary>Busca un intento por referencia confirmada por el proveedor, con su orden.</summary>
    Task<PaymentAttempt> GetByReferenceAsync(string reference, CancellationToken cancellationToken = default);

    /// <summary>Busca el intento de una orden por su identificador público, con su orden asociada.</summary>
    Task<PaymentAttempt> GetByPublicOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Busca el intento Izipay de una transacción, con su orden y su sesión.</summary>
    Task<PaymentAttempt> GetByIzipayTransactionAsync(string transaction, CancellationToken cancellationToken = default);

    /// <summary>Reserva el intento serializando los intentos pendientes de la cuenta.</summary>
    Task<PaymentReservationResult> ReserveAsync(int accountId, PaymentAttempt attempt, CancellationToken cancellationToken = default);

    /// <summary>Finaliza una sesión Izipay reservada sin guardar el token ni sobrescribir un resultado anterior.</summary>
    Task<bool> FinishIzipaySessionAsync(long attemptId, string transaction, bool receivedSession, CancellationToken cancellationToken = default);

    /// <summary>Vincula una referencia verificada mientras la preparación no tenga un resultado confirmado.</summary>
    Task<bool> LinkReconciledReferenceAsync(long attemptId, string reference, CancellationToken cancellationToken = default);

    /// <summary>Finaliza la preparación sin sobrescribir una referencia ya recuperada por otra solicitud.</summary>
    Task<PaymentAttempt> FinishPreparationAsync(long attemptId, string reference, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pasa un intento en <c>Preparando</c> (sin referencia) a <c>RequiresAuthentication</c> y guarda la huella del token y
    /// del dispositivo. Devuelve falso si el intento ya cambió.
    /// </summary>
    Task<bool> MarkRequiresAuthenticationAsync(long attemptId, string fingerprint, CancellationToken cancellationToken = default);

    /// <summary>
    /// Toma la única continuación 3DS permitida: pasa el intento de <c>RequiresAuthentication</c> a <c>Preparando</c> solo
    /// si la huella coincide y la cuenta, la empresa, el titular y el vencimiento siguen vigentes bajo bloqueo.
    /// </summary>
    Task<bool> TakeAuthenticationContinuationAsync(int accountId, int companyId, Guid userPublicId, long attemptId, string fingerprint, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cierra sin cobro el intento de una orden, bajo bloqueo de la cuenta y en la misma transacción que su auditoría,
    /// solo si no tiene pago verificado y venció su última posibilidad de cobro (orden o sesión) más la gracia indicada.
    /// </summary>
    Task<AttemptClosingResult> CloseWithoutPaymentAsync(Guid orderId, Guid operatorId, string reason, TimeSpan grace, DateTime nowUtc, CancellationToken cancellationToken = default);
}