using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Datos necesarios para registrar una intención de contratación idempotente.</summary>
/// <param name="PlanCode">Código del plan seleccionado.</param>
/// <param name="Cycle">Ciclo mensual o anual.</param>
/// <param name="ExpectedAmount">Precio referencial mostrado al usuario, en soles.</param>
/// <param name="IdempotencyKey">Identificador único del intento, conservado entre reintentos.</param>
public sealed record SubscriptionOrderRequest(string PlanCode, BillingCycle Cycle, decimal ExpectedAmount, Guid IdempotencyKey);