using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>Orden y registros de pago relacionados para consulta de la cuenta titular.</summary>
public sealed record OrderWithPayment(SubscriptionOrder Order, PaymentAttempt Attempt, VerifiedPayment Payment, SubscriptionPeriod Period, CouponRedemption Redemption = null, TransferVoucher Voucher = null);