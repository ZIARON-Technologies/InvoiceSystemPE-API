using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Autorización y token temporal de prueba; no incluye datos completos de tarjeta.</summary>
public sealed record PaymentCardRequest(Guid IdempotencyKey, bool AcceptsTerms, string TermsVersion, string Token, GatewayCustomerData Contact, string ConditionFingerprint = null)
{
    /// <summary>Evita exponer el token en registros accidentales.</summary>
    public override string ToString()
    {
        return nameof(PaymentCardRequest);
    }
}