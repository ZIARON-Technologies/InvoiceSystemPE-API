using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Solicitud de cambio de plan con importe confirmado y clave de idempotencia.</summary>
public sealed record ChangeOrderRequest(string PlanCode, BillingCycle Cycle, bool OnFinish, decimal ExpectedAmount, Guid IdempotencyKey);