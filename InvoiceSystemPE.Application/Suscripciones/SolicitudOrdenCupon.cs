using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Plan y desglose mostrado que se desea reservar con un cupón.</summary>
public sealed record SolicitudOrdenCupon(string CodigoPlan, CicloFacturacion Ciclo, string CodigoCupon, decimal PrecioEsperado, decimal DescuentoEsperado, Guid ClaveIdempotencia);