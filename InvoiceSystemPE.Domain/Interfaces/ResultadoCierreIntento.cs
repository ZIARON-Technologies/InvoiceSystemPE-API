namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Resultado de cerrar un intento de pago sin cobro.</summary>
public enum ResultadoCierreIntento
{
    /// <summary>El intento quedó cerrado y dejó de bloquear nuevos pagos.</summary>
    Cerrado,

    /// <summary>No existe un intento para la orden.</summary>
    NoEncontrado,

    /// <summary>El intento tiene un pago verificado: hay que conciliarlo, no cerrarlo.</summary>
    TienePago,

    /// <summary>Todavía puede llegar un pago (no venció el plazo de gracia).</summary>
    NoVencido,

    /// <summary>El estado no admite cierre (ya cerrado o renovación reservada).</summary>
    EstadoNoPermitido,

    /// <summary>El operador ya no está activo o no tiene verificación en dos pasos.</summary>
    OperadorNoValido
}