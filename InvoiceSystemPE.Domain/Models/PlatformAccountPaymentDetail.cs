using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>Pago verificado y su estado operativo, sin referencias de la pasarela.</summary>
public sealed record PlatformAccountPaymentDetail(Guid PaymentId, Guid OrderId, PaymentAttemptMethod Method, decimal Amount, string Currency, DateTime VerifiedAt, bool AppliedPeriod, long ReturnedCents, bool DisputeDetected, bool ReversalDetected, bool RequiredReview);