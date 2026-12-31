using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos contrastados para reservar un uso promocional a una orden.</summary>
public sealed record CouponReservationRequest(int AccountId, Guid OwnerId, string PlanCode, BillingCycle Cycle, string CouponCode, decimal ExpectedPrice, decimal ExpectedDiscount, Guid IdempotencyKey, DateTime ReservationExpiresAt);