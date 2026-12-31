namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Resultado de reservar un intento de pago para una cuenta.</summary>
public enum ResultadoReservaPago
{
    /// <summary>La reserva se creó correctamente.</summary>
    Creada,

    /// <summary>La misma orden ya tiene un intento.</summary>
    ExisteMismaOrden,

    /// <summary>Otra orden de la cuenta tiene un intento pendiente de resolver.</summary>
    ExisteOtraOrdenPendiente
}