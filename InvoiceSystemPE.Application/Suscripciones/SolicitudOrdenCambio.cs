using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Solicitud de cambio de plan con importe confirmado y clave de idempotencia.</summary>
public sealed record SolicitudOrdenCambio(string CodigoPlan, CicloFacturacion Ciclo, bool AlFinalizar, decimal ImporteEsperado, Guid ClaveIdempotencia);