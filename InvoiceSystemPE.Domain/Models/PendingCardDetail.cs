using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos mínimos de una tarjeta cuyo registro o eliminación requiere seguimiento.</summary>
public sealed record PendingCardDetail(Guid CardId, Guid AccountId, string Account, PaymentCardStatus Status, DateTime CreatedAt, DateTime? RequestedDeletionAt, bool HasCustomerReference, bool HasCardReference);