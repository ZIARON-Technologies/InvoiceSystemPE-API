using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Vista informativa del precio vigente; no crea una orden ni garantiza el precio futuro.</summary>
/// <param name="PlanCode">Código del plan seleccionado.</param>
/// <param name="PlanName">Nombre del plan seleccionado.</param>
/// <param name="Cycle">Ciclo seleccionado.</param>
/// <param name="ReferentialAmount">Precio vigente del catálogo en soles.</param>
/// <param name="QueriedAt">Instante UTC en que se consultó el catálogo.</param>
/// <param name="IsReferential">Indica que aún no existe orden ni pago.</param>
public sealed record PlanQuote(string PlanCode, string PlanName, BillingCycle Cycle, decimal ReferentialAmount, DateTime QueriedAt, bool IsReferential);