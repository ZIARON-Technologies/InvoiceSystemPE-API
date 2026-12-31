namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Beneficio comercial de un plan; vive en datos para no fijar textos en la interfaz.</summary>
public class PlanBenefit
{
    /// <summary>Identificador interno.</summary>
    public short Id { get; set; }

    /// <summary>Plan al que pertenece.</summary>
    public short PlanId { get; set; }

    /// <summary>Texto claro y visible para el cliente.</summary>
    public string Text { get; set; }

    /// <summary>Orden dentro de la tarjeta.</summary>
    public short Order { get; set; }

    /// <summary>Navegación al plan.</summary>
    public SubscriptionPlan Plan { get; set; }
}