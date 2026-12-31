namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Clave para registrar una orden sin duplicar reintentos.</summary>
public sealed record OrdenPropuestaPersonalizadaEntrada(Guid ClaveIdempotencia);