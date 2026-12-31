using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Plan y ciclo comercial que desea consultar el propietario de la cuenta.</summary>
/// <param name="PlanCode">Código del plan publicado en el catálogo.</param>
/// <param name="Cycle">Ciclo mensual o anual.</param>
public sealed record PlanQuoteRequest(string PlanCode, BillingCycle Cycle);