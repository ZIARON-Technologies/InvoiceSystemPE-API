using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>Protector reversible y visible para pruebas: deja ver que el valor guardado no es el secreto original.</summary>
internal sealed class FakeProtector : ISensitiveDataProtector
{
    private const string Prefix = "protegido:";

    /// <summary>Protege un valor antes de persistirlo.</summary>
    public string Protect(string value) => Prefix + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(value));

    /// <summary>Recupera un valor previamente protegido.</summary>
    public string Unprotect(string protectedValue) => System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(protectedValue[Prefix.Length..]));
}