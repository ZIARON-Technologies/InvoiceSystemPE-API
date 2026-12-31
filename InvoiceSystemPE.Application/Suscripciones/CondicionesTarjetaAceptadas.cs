namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Texto y huella de las condiciones que aceptó el titular.</summary>
public sealed record CondicionesTarjetaAceptadas(string Version, string Url, string Texto, string Huella, DateTime AceptadoEl);