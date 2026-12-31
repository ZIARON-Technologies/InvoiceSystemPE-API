namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Registro de tarjeta tokenizada por cuenta; nunca contiene PAN, CVV ni token temporal.</summary>
public sealed class PaymentCard : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público de la tarjeta.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta titular.</summary>
    public int AccountId { get; set; }

    /// <summary>Clave elegida por el cliente para evitar registros duplicados.</summary>
    public Guid IdempotencyKey { get; set; }

    /// <summary>Propietario que aceptó guardar la referencia.</summary>
    public Guid AcceptedBy { get; set; }

    /// <summary>Instante UTC de aceptación.</summary>
    public DateTime AcceptedAt { get; set; }

    /// <summary>Versión de las condiciones mostradas al titular.</summary>
    public string TermsVersion { get; set; }

    /// <summary>Texto íntegro de las condiciones aceptadas.</summary>
    public byte[] TermsTextUtf8 { get; set; }

    /// <summary>Huella SHA-256 del texto aceptado.</summary>
    public string ConditionFingerprint { get; set; }

    /// <summary>Dirección publicada al aceptar las condiciones.</summary>
    public string TermsUrl { get; set; }

    /// <summary>Etapa del registro y conciliación.</summary>
    public PaymentCardStatus Status { get; set; }

    /// <summary>Referencia de cliente cifrada mediante el protector de datos de la aplicación.</summary>
    public string ProtectedCustomer { get; set; }

    /// <summary>Referencia de tarjeta cifrada mediante el protector de datos de la aplicación.</summary>
    public string ProtectedCard { get; set; }

    /// <summary>Marca visible para el titular.</summary>
    public string Brand { get; set; }

    /// <summary>Últimos cuatro dígitos visibles, nunca el número completo.</summary>
    public string LastFour { get; set; }

    /// <summary>Fecha UTC en que se retiró la tarjeta, si corresponde.</summary>
    public DateTime? WithdrawnAt { get; set; }

    /// <summary>Instante UTC en que se reservó la única solicitud de eliminación en la pasarela.</summary>
    public DateTime? RequestedDeletionAt { get; set; }

    /// <summary>Instante UTC en que el proveedor confirmó la eliminación.</summary>
    public DateTime? ConfirmedDeletionAt { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Account Account { get; set; }
}