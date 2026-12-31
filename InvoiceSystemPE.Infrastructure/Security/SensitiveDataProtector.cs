using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.DataProtection;

namespace InvoiceSystemPE.Infrastructure.Security;

/// <summary>Protege semillas MFA mediante ASP.NET Core Data Protection antes de guardarlas en la base de datos.</summary>
public sealed class SensitiveDataProtector(IDataProtectionProvider provider) : ISensitiveDataProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("InvoiceSystemPE.Security.Mfa.v1");

    /// <summary>Protege un valor antes de persistirlo.</summary>
    public string Protect(string value)
    {
        return _protector.Protect(value);
    }

    /// <summary>Recupera un valor previamente protegido.</summary>
    public string Unprotect(string protectedValue)
    {
        return _protector.Unprotect(protectedValue);
    }
}