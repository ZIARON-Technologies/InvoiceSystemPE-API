using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Monitoring;

/// <summary>Estado de preparación: si la aplicación y sus dependencias pueden atender solicitudes.</summary>
/// <param name="Status"><c>OK</c> si todas las dependencias respondieron; si no, <c>UNAVAILABLE</c>.</param>
/// <param name="Version">Versión de la aplicación.</param>
/// <param name="TimestampUtc">Hora UTC de la verificación.</param>
/// <param name="Dependencies">Estado de cada dependencia comprobada.</param>
public sealed record ReadinessStatus(string Status, string Version, DateTime TimestampUtc, IReadOnlyList<CheckedDependency> Dependencies);