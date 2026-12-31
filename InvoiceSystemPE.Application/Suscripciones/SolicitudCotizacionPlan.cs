using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Plan y ciclo comercial que desea consultar el propietario de la cuenta.</summary>
/// <param name="CodigoPlan">Código del plan publicado en el catálogo.</param>
/// <param name="Ciclo">Ciclo mensual o anual.</param>
public sealed record SolicitudCotizacionPlan(string CodigoPlan, CicloFacturacion Ciclo);