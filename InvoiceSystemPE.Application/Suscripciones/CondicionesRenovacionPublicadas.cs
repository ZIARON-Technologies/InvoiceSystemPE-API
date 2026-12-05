namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Versión y ubicación del texto que el titular debe revisar antes de aceptar.</summary>
public sealed record CondicionesRenovacionPublicadas(string Version, string Url, bool CobroAutomaticoDisponible, string Texto, string Huella);