namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Condiciones que el titular debe revisar antes de guardar una tarjeta de prueba.</summary>
public sealed record CondicionesTarjetaPublicadas(string Version, string Url, bool RegistroDisponible, string Texto, string Huella);