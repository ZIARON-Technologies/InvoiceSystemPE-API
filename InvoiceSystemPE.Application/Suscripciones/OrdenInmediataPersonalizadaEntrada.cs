namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Desglose confirmado para crear una orden de mejora inmediata.</summary>
public sealed record OrdenInmediataPersonalizadaEntrada(Guid ClaveIdempotencia, bool Acepta, CotizacionPropuestaInmediata Cotizacion);