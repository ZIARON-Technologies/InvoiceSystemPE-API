using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Datos visibles y estado de una tarjeta tokenizada.</summary>
public sealed record PaymentCardDetail(Guid Id, PaymentCardStatus Status, string Brand, string LastFour, DateTime AcceptedAt, bool PendingDeletion, bool DeletedInProvider);