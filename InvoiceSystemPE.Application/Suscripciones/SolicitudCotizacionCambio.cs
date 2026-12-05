using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Plan y momento solicitados para consultar un cambio referencial.</summary>
/// <param name="CodigoPlan">Código del plan de destino.</param>
/// <param name="Ciclo">Ciclo mensual o anual de destino.</param>
/// <param name="AlFinalizar">Si es verdadero, el cambio comenzaría al finalizar el período actual.</param>
public sealed record SolicitudCotizacionCambio(string CodigoPlan, CicloFacturacion Ciclo, bool AlFinalizar);