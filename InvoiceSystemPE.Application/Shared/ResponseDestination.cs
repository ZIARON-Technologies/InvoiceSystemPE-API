namespace InvoiceSystemPE.Application.Shared;

/// <summary>Destino al que se envió una comunicación.</summary>
/// <param name="Destination">Dirección o teléfono mostrado al usuario.</param>
public sealed record ResponseDestination(string Destination);