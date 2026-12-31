namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Reserva o aplicación de un cupón a una orden, con sus condiciones inmutables.</summary>
public sealed class RedencionCupon : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Cupón de origen.</summary>
    public long CuponId { get; set; }

    /// <summary>Cuenta titular.</summary>
    public int CuentaId { get; set; }

    /// <summary>Orden a la que se destina el uso.</summary>
    public long OrdenId { get; set; }

    /// <summary>Estado de la reserva o aplicación.</summary>
    public EstadoRedencionCupon Estado { get; set; }

    /// <summary>Vencimiento de la reserva; nulo no libera automáticamente el uso.</summary>
    public DateTime? ReservaVenceEl { get; set; }

    /// <summary>Porcentaje pactado al reservar.</summary>
    public decimal Porcentaje { get; set; }

    /// <summary>Descuento calculado en soles.</summary>
    public decimal Descuento { get; set; }

    /// <summary>Cupón de origen.</summary>
    public CuponPromocional Cupon { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Cuenta Cuenta { get; set; }

    /// <summary>Orden asociada.</summary>
    public OrdenContratacion Orden { get; set; }
}