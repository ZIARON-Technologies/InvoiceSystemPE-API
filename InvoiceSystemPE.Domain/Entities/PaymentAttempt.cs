namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Intento de preparar el checkout externo de una orden comercial.</summary>
public sealed class PaymentAttempt : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Orden comercial asociada.</summary>
    public long SubscriptionOrderId { get; set; }

    /// <summary>Medio de pago de la reserva, excluyente con otros intentos de la cuenta.</summary>
    public PaymentAttemptMethod Method { get; set; } = PaymentAttemptMethod.Order;

    /// <summary>Estado de preparación del checkout, no de confirmación del pago.</summary>
    public PaymentAttemptStatus Status { get; set; }

    /// <summary>Referencia asignada por el proveedor cuando se obtiene una respuesta verificable.</summary>
    public string ProviderReference { get; set; }

    /// <summary>
    /// SHA-256 (hex) del token temporal y del dispositivo del primer cargo cuando el proveedor pidió autenticación 3DS.
    /// Sirve para exigir los mismos datos en la continuación; no permite recuperar el token.
    /// </summary>
    public string AuthenticationFingerprint { get; set; }

    /// <summary>Vencimiento UTC de la orden externa.</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>Identificador público del propietario que confirmó las condiciones.</summary>
    public Guid? AcceptedBy { get; set; }

    /// <summary>Instante UTC de la confirmación de condiciones.</summary>
    public DateTime? AcceptedAt { get; set; }

    /// <summary>Datos de correlación Izipay, si este intento usa dicha pasarela.</summary>
    public IzipaySession IzipaySession { get; set; }

    /// <summary>Orden comercial asociada.</summary>
    public SubscriptionOrder Order { get; set; }
}