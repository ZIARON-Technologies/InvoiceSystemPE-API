using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Plan y cupón que se desean simular, sin reservar su uso.</summary>
public sealed record SolicitudCotizacionCupon(string CodigoPlan, CicloFacturacion Ciclo, string CodigoCupon);