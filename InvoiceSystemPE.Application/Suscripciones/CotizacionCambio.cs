using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Simulación informativa; no reserva precio, no cobra y no programa el cambio.</summary>
/// <param name="CodigoPlan">Código del plan de destino.</param>
/// <param name="NombrePlan">Nombre del plan de destino.</param>
/// <param name="Ciclo">Ciclo de destino.</param>
/// <param name="AlFinalizar">Indica si el cambio sería al terminar el período actual.</param>
/// <param name="ConsultadoEl">Instante UTC de cálculo.</param>
/// <param name="InicioPropuesto">Instante UTC propuesto para el cambio.</param>
/// <param name="FinPropuesto">Instante UTC propuesto para finalizar el período.</param>
/// <param name="PrecioPeriodo">Precio completo del plan de destino en soles.</param>
/// <param name="CreditoNoConsumido">Valor proporcional referencial del período actual.</param>
/// <param name="CostoProporcional">Costo proporcional referencial del destino o precio completo si es al finalizar.</param>
/// <param name="ImporteReferencial">Importe referencial sin reservar ni cobrar.</param>
/// <param name="DescuentoPromocional">Descuento de la promoción, independiente del crédito.</param>
public sealed record CotizacionCambio(string CodigoPlan, string NombrePlan, CicloFacturacion Ciclo, bool AlFinalizar, DateTime ConsultadoEl, DateTime InicioPropuesto, DateTime FinPropuesto, decimal PrecioPeriodo, decimal CreditoNoConsumido, decimal CostoProporcional, decimal ImporteReferencial, decimal DescuentoPromocional = 0);