using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Simulación informativa; no reserva precio, no cobra y no programa el cambio.</summary>
/// <param name="PlanCode">Código del plan de destino.</param>
/// <param name="PlanName">Nombre del plan de destino.</param>
/// <param name="Cycle">Ciclo de destino.</param>
/// <param name="OnFinish">Indica si el cambio sería al terminar el período actual.</param>
/// <param name="QueriedAt">Instante UTC de cálculo.</param>
/// <param name="ProposedStart">Instante UTC propuesto para el cambio.</param>
/// <param name="ProposedEnd">Instante UTC propuesto para finalizar el período.</param>
/// <param name="PeriodPrice">Precio completo del plan de destino en soles.</param>
/// <param name="ConsumedNotCredit">Valor proporcional referencial del período actual.</param>
/// <param name="ProportionalCost">Costo proporcional referencial del destino o precio completo si es al finalizar.</param>
/// <param name="ReferentialAmount">Importe referencial sin reservar ni cobrar.</param>
/// <param name="PromoDiscount">Descuento de la promoción, independiente del crédito.</param>
public sealed record ChangeQuote(string PlanCode, string PlanName, BillingCycle Cycle, bool OnFinish, DateTime QueriedAt, DateTime ProposedStart, DateTime ProposedEnd, decimal PeriodPrice, decimal ConsumedNotCredit, decimal ProportionalCost, decimal ReferentialAmount, decimal PromoDiscount = 0);