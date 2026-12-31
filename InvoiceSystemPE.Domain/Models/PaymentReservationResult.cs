namespace InvoiceSystemPE.Domain.Models;

/// <summary>Resultado de reservar un intento de pago para una cuenta.</summary>
public enum PaymentReservationResult
{
    /// <summary>La reserva se creó correctamente.</summary>
    Created,

    /// <summary>La misma orden ya tiene un intento.</summary>
    ExistsSameOrder,

    /// <summary>Otra orden de la cuenta tiene un intento pendiente de resolver.</summary>
    ExistsPendingOtherOrder
}