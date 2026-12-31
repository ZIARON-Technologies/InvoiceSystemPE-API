namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Regla promocional configurable; su existencia no implica que se haya aplicado a una orden.</summary>
public sealed class PromoCoupon : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Código comercial normalizado.</summary>
    public string Code { get; set; }

    /// <summary>Porcentaje de descuento sobre el precio aplicable.</summary>
    public decimal Percentage { get; set; }

    /// <summary>Inicio UTC incluido para aceptar el cupón.</summary>
    public DateTime ValidFrom { get; set; }

    /// <summary>Fin UTC exclusivo, o nulo sin fecha final.</summary>
    public DateTime? ValidUntil { get; set; }

    /// <summary>Duración en días o nulo cuando se usan meses o no tiene límite.</summary>
    public int? DurationDays { get; set; }

    /// <summary>Duración en meses o nulo cuando se usan días o no tiene límite.</summary>
    public int? DurationMonths { get; set; }

    /// <summary>Número máximo de redenciones o nulo sin límite.</summary>
    public int? MaxUses { get; set; }

    /// <summary>Plan restringido o nulo para todos los planes elegibles.</summary>
    public short? PlanId { get; set; }

    /// <summary>Cuenta destinataria o nulo para cualquier cuenta elegible.</summary>
    public int? AccountId { get; set; }

    /// <summary>Indica si puede ofrecerse a nuevos usos.</summary>
    public bool Active { get; set; } = true;

    /// <summary>Plan opcional.</summary>
    public SubscriptionPlan Plan { get; set; }

    /// <summary>Cuenta destinataria opcional.</summary>
    public Account Account { get; set; }
}