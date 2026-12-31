namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Protege secretos que la aplicación debe recuperar, como la semilla TOTP cifrada.</summary>
public interface ISensitiveDataProtector
{
    /// <summary>Protege un valor antes de persistirlo.</summary>
    string Protect(string value);

    /// <summary>Recupera un valor previamente protegido.</summary>
    string Unprotect(string protectedValue);
}