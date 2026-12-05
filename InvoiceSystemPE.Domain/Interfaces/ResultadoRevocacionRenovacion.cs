namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Resultado de revocar la renovación y estado de un intento ya iniciado.</summary>
public sealed record ResultadoRevocacionRenovacion(bool Revocada, bool CargoPendiente);