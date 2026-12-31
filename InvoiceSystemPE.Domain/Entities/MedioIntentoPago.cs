namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Medio utilizado para reservar un intento de pago.</summary>
public enum MedioIntentoPago : byte
{
    /// <summary>Orden asíncrona del proveedor.</summary>
    Orden = 1,

    /// <summary>Cargo inmediato con token temporal del proveedor.</summary>
    CargoTokenizado = 2,

    /// <summary>Cargo recurrente mediante tarjeta tokenizada de la cuenta.</summary>
    CargoRecurrente = 3,

    /// <summary>Sesión de checkout del proveedor Izipay.</summary>
    Izipay = 4
}