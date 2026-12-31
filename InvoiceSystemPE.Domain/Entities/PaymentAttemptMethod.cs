namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Medio utilizado para reservar un intento de pago.</summary>
public enum PaymentAttemptMethod : byte
{
    /// <summary>Orden asíncrona del proveedor.</summary>
    Order = 1,

    /// <summary>Cargo inmediato con token temporal del proveedor.</summary>
    TokenizedCharge = 2,

    /// <summary>Cargo recurrente mediante tarjeta tokenizada de la cuenta.</summary>
    RecurringCharge = 3,

    /// <summary>Sesión de checkout del proveedor Izipay.</summary>
    Izipay = 4
}