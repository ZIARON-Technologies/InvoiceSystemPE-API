namespace InvoiceSystemPE.Domain.Models;

/// <summary>Cursor interno y autorización candidata a una renovación de prueba.</summary>
public sealed record RenewalCandidate(long Cursor, Guid AuthorizationId);