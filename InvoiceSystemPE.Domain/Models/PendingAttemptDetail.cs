using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos mínimos de un intento que requiere seguimiento, sin credenciales ni datos de tarjeta.</summary>
public sealed record PendingAttemptDetail(Guid AttemptId, Guid OrderId, Guid AccountId, string Account, PaymentAttemptMethod Method, PaymentAttemptStatus Status, decimal Amount, DateTime CreatedAt, DateTime ExpiresAt, bool HasReference);