using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Monitoreo;

/// <summary>Estado de preparación: si la aplicación y sus dependencias pueden atender solicitudes.</summary>
/// <param name="Status"><c>OK</c> si todas las dependencias respondieron; si no, <c>NO_DISPONIBLE</c>.</param>
/// <param name="Version">Versión de la aplicación.</param>
/// <param name="TimestampUtc">Hora UTC de la verificación.</param>
/// <param name="Dependencias">Estado de cada dependencia comprobada.</param>
public sealed record EstadoPreparacion(string Status, string Version, DateTime TimestampUtc, IReadOnlyList<DependenciaVerificada> Dependencias);