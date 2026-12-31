using InvoiceSystemPE.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Comprueba el aislamiento criptográfico de referencias de pago sin claves externas.</summary>
[TestFixture]
public sealed class CardReferenceProtectorTests
{
    /// <summary>La referencia solo se recupera con la cuenta, tarjeta y tipo originales.</summary>
    [Test]
    public void Reference_protected_not_can_exchange_between_contexts()
    {
        var protector = new CardReferenceProtector(new EphemeralDataProtectionProvider());
        var card = Guid.NewGuid();
        var protectedValue = protector.Protect(1, card, false, "crd_test_ficticia");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(protectedValue, Does.Not.Contain("crd_test_ficticia"));
            Assert.That(protector.Unprotect(1, card, false, protectedValue), Is.EqualTo("crd_test_ficticia"));
        }
        Assert.Throws<CryptographicException>(() => protector.Unprotect(2, card, false, protectedValue));
        Assert.Throws<CryptographicException>(() => protector.Unprotect(1, Guid.NewGuid(), false, protectedValue));
        Assert.Throws<CryptographicException>(() => protector.Unprotect(1, card, true, protectedValue));
        Assert.Throws<ArgumentException>(() => protector.Protect(0, card, false, "crd_test_ficticia"));
    }
}