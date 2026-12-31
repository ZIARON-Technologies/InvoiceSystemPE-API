using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using System.Globalization;

namespace InvoiceSystemPE.Infrastructure.Security;

/// <summary>Protege referencias de pago con Data Protection y aislamiento por cuenta y tarjeta.</summary>
public sealed class CardReferenceProtector(IDataProtectionProvider provider) : ICardReferenceProtector
{
    /// <summary>Cifra una referencia de cliente o tarjeta en el contexto indicado.</summary>
    public string Protect(int accountId, Guid cardId, bool isCustomer, string reference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        return CreateProtector(accountId, cardId, isCustomer).Protect(reference);
    }

    /// <summary>Recupera la referencia solo con el contexto original.</summary>
    public string Unprotect(int accountId, Guid cardId, bool isCustomer, string protectedValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedValue);
        return CreateProtector(accountId, cardId, isCustomer).Unprotect(protectedValue);
    }

    private IDataProtector CreateProtector(int accountId, Guid cardId, bool isCustomer)
    {
        if (accountId <= 0 || cardId == Guid.Empty)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message108);
        }

        return provider.CreateProtector("InvoiceSystemPE.Payments.Referencias.v1", accountId.ToString(CultureInfo.InvariantCulture), cardId.ToString("N"), isCustomer ? "customer" : "card");
    }
}