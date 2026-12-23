namespace InvoiceSystemPE.Application.Comun;

/// <summary>Destino al que se envió una comunicación.</summary>
/// <param name="Destino">Dirección o teléfono mostrado al usuario.</param>
public sealed record DestinoRespuesta(string Destino);