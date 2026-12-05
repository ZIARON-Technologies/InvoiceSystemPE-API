namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Estimación informativa de la renovación autorizada; no reserva ni realiza un cobro.</summary>
public sealed record ProyeccionRenovacion(DateTime InicioPropuesto, DateTime FinPropuesto, decimal PrecioPeriodo, decimal DescuentoPromocional, decimal ImporteReferencial, decimal ImporteMaximo, string Moneda, bool DentroDelLimite, bool CobroAutomaticoDisponible);