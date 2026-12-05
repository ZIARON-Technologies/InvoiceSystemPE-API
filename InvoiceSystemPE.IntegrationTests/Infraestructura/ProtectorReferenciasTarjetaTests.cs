using InvoiceSystemPE.Infrastructure.Seguridad;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Comprueba el aislamiento criptográfico de referencias de pago sin claves externas.</summary>
[TestFixture]
public sealed class ProtectorReferenciasTarjetaTests
{
    /// <summary>La referencia solo se recupera con la cuenta, tarjeta y tipo originales.</summary>
    [Test]
    public void Referencia_protegida_no_se_puede_intercambiar_entre_contextos()
    {
        var protector = new ProtectorReferenciasTarjeta(new EphemeralDataProtectionProvider());
        var tarjeta = Guid.NewGuid();
        var protegido = protector.Proteger(1, tarjeta, false, "crd_test_ficticia");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(protegido, Does.Not.Contain("crd_test_ficticia"));
            Assert.That(protector.Desproteger(1, tarjeta, false, protegido), Is.EqualTo("crd_test_ficticia"));
        }
        Assert.Throws<CryptographicException>(() => protector.Desproteger(2, tarjeta, false, protegido));
        Assert.Throws<CryptographicException>(() => protector.Desproteger(1, Guid.NewGuid(), false, protegido));
        Assert.Throws<CryptographicException>(() => protector.Desproteger(1, tarjeta, true, protegido));
        Assert.Throws<ArgumentException>(() => protector.Proteger(0, tarjeta, false, "crd_test_ficticia"));
    }
}