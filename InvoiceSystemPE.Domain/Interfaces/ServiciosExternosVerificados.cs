namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Estado de los servicios externos en una comprobación.</summary>
/// <param name="VerificadoUtc">Hora UTC de la comprobación (puede venir de la caché).</param>
/// <param name="Servicios">Estado de cada servicio, siempre en el mismo orden.</param>
public sealed record ServiciosExternosVerificados(DateTime VerificadoUtc, IReadOnlyList<ServicioExternoVerificado> Servicios);