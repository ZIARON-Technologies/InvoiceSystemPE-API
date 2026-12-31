namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Reserva o aplicación de un cupón a una orden, con sus condiciones inmutables.</summary>
public sealed class CouponRedemption : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Cupón de origen.</summary>
    public long CouponId { get; set; }

    /// <summary>Cuenta titular.</summary>
    public int AccountId { get; set; }

    /// <summary>Orden a la que se destina el uso.</summary>
    public long OrderId { get; set; }

    /// <summary>Estado de la reserva o aplicación.</summary>
    public CouponRedemptionStatus Status { get; set; }

    /// <summary>Vencimiento de la reserva; nulo no libera automáticamente el uso.</summary>
    public DateTime? ReservationExpiresAt { get; set; }

    /// <summary>Porcentaje pactado al reservar.</summary>
    public decimal Percentage { get; set; }

    /// <summary>Descuento calculado en soles.</summary>
    public decimal Discount { get; set; }

    /// <summary>Cupón de origen.</summary>
    public PromoCoupon Coupon { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Account Account { get; set; }

    /// <summary>Orden asociada.</summary>
    public SubscriptionOrder Order { get; set; }
}