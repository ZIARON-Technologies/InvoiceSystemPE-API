namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Estado de una reserva o aplicación de cupón.</summary>
public enum CouponRedemptionStatus : byte
{
    /// <summary>Uso reservado temporalmente.</summary>
    Reserved = 1,

    /// <summary>Uso aplicado a una contratación confirmada.</summary>
    Applied = 2,

    /// <summary>Reserva liberada sin contratar.</summary>
    Released = 3
}