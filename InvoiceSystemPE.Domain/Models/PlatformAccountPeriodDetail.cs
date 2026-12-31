using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>Condiciones históricas de un período contratado, sin datos del medio de pago.</summary>
public sealed record PlatformAccountPeriodDetail(string PlanCode, string PlanName, BillingCycle Cycle, decimal Amount, string Currency, DateTime Start, DateTime End, bool BlockedByPayment, int? MaxCompanies, int? MaxUsers, int? MaxMonthlyDocuments, bool AllowsApi);