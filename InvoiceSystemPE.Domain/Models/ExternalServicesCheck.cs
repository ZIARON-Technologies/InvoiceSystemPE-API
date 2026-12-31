namespace InvoiceSystemPE.Domain.Models;

/// <summary>Estado de los servicios externos en una comprobación.</summary>
/// <param name="VerifiedUtc">Hora UTC de la comprobación (puede venir de la caché).</param>
/// <param name="Services">Estado de cada servicio, siempre en el mismo orden.</param>
public sealed record ExternalServicesCheck(DateTime VerifiedUtc, IReadOnlyList<CheckedExternalService> Services);