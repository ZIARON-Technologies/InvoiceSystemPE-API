using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Datos necesarios para registrar una intención de contratación idempotente.</summary>
/// <param name="CodigoPlan">Código del plan seleccionado.</param>
/// <param name="Ciclo">Ciclo mensual o anual.</param>
/// <param name="ImporteEsperado">Precio referencial mostrado al usuario, en soles.</param>
/// <param name="ClaveIdempotencia">Identificador único del intento, conservado entre reintentos.</param>
public sealed record SolicitudOrdenContratacion(string CodigoPlan, CicloFacturacion Ciclo, decimal ImporteEsperado, Guid ClaveIdempotencia);