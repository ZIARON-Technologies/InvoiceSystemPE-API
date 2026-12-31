namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Cálculo informativo de una mejora inmediata, sin reservar, contratar ni cobrar.</summary>
public sealed record CotizacionPropuestaInmediata(Guid PropuestaId, DateTime ConsultadoEl, DateTime FinPeriodo, decimal PrecioCiclo, decimal CreditoNoConsumido, decimal CostoProporcional, decimal ImporteReferencial);