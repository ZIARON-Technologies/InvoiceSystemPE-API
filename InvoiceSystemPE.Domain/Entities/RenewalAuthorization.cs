using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Condiciones expresas de renovación de una cuenta; no representa un cobro.</summary>
public sealed class RenewalAuthorization : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta titular.</summary>
    public int AccountId { get; set; }

    /// <summary>Tarjeta tokenizada elegida.</summary>
    public long PaymentCardId { get; set; }

    /// <summary>Período vigente o próximo al que se aplica la autorización; las reservas conservan el historial.</summary>
    public long SubscriptionPeriodId { get; set; }

    /// <summary>Código del plan aceptado.</summary>
    public string PlanCode { get; set; }

    /// <summary>Frecuencia del plan aceptado.</summary>
    public BillingCycle Cycle { get; set; }

    /// <summary>Importe máximo autorizado para un ciclo.</summary>
    public decimal MaxAmount { get; set; }

    /// <summary>Moneda del importe máximo.</summary>
    public string Currency { get; set; }

    /// <summary>Versión de condiciones aceptadas.</summary>
    public string TermsVersion { get; set; }

    /// <summary>Texto íntegro aceptado, codificado en UTF-8.</summary>
    public byte[] TermsTextUtf8 { get; set; }

    /// <summary>Huella SHA-256 del texto aceptado.</summary>
    public string ConditionFingerprint { get; set; }

    /// <summary>Dirección publicada al aceptar las condiciones.</summary>
    public string TermsUrl { get; set; }

    /// <summary>Propietario que otorgó la autorización.</summary>
    public Guid AcceptedBy { get; set; }

    /// <summary>Instante UTC de aceptación.</summary>
    public DateTime AcceptedAt { get; set; }

    /// <summary>Instante UTC de revocación, si existe.</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>Propietario que revocó la autorización.</summary>
    public Guid? RevokedBy { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Account Account { get; set; }

    /// <summary>Tarjeta seleccionada.</summary>
    public PaymentCard PaymentCard { get; set; }

    /// <summary>Período de referencia.</summary>
    public SubscriptionPeriod SubscriptionPeriod { get; set; }
}