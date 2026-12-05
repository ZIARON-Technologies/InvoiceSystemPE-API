namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Estado de una reserva o aplicación de cupón.</summary>
public enum EstadoRedencionCupon : byte
{
    /// <summary>Uso reservado temporalmente.</summary>
    Reservada = 1,

    /// <summary>Uso aplicado a una contratación confirmada.</summary>
    Aplicada = 2,

    /// <summary>Reserva liberada sin contratar.</summary>
    Liberada = 3
}