namespace InvoiceSystemPE.Application.Monitoring;

/// <summary>Estado de disponibilidad, versión de la aplicación y hora UTC.</summary>
/// <param name="Status">Siempre <c>OK</c> cuando la aplicación responde.</param>
/// <param name="Version">Versión de la aplicación.</param>
/// <param name="TimestampUtc">Hora UTC del servidor.</param>
public sealed record HealthStatus(string Status, string Version, DateTime TimestampUtc);