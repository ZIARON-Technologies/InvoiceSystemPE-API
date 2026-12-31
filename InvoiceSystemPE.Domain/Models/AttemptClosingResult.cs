namespace InvoiceSystemPE.Domain.Models;

/// <summary>Resultado de cerrar un intento de pago sin cobro.</summary>
public enum AttemptClosingResult
{
    /// <summary>El intento quedó cerrado y dejó de bloquear nuevos pagos.</summary>
    Closed,

    /// <summary>No existe un intento para la orden.</summary>
    NotFound,

    /// <summary>El intento tiene un pago verificado: hay que conciliarlo, no cerrarlo.</summary>
    HasPayment,

    /// <summary>Todavía puede llegar un pago (no venció el plazo de gracia).</summary>
    NotExpired,

    /// <summary>El estado no admite cierre (ya cerrado o renovación reservada).</summary>
    AllowedNotStatus,

    /// <summary>El operador ya no está activo o no tiene verificación en dos pasos.</summary>
    ValidNotOperator
}