namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Cursor interno y autorización candidata a una renovación de prueba.</summary>
public sealed record CandidatoRenovacion(long Cursor, Guid AutorizacionId);