using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Plan y momento solicitados para consultar un cambio referencial.</summary>
/// <param name="PlanCode">Código del plan de destino.</param>
/// <param name="Cycle">Ciclo mensual o anual de destino.</param>
/// <param name="OnFinish">Si es verdadero, el cambio comenzaría al finalizar el período actual.</param>
public sealed record ChangeQuoteRequest(string PlanCode, BillingCycle Cycle, bool OnFinish);