namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Aceptación expresa de la fotografía completa mostrada al propietario.</summary>
public sealed record SolicitudAceptacionCambio(bool Acepta, OrdenContratacionDetalle Condiciones);