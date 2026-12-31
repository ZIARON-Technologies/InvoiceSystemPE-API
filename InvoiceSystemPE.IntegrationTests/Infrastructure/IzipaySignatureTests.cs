using InvoiceSystemPE.Infrastructure.Payments;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Verifica la firma de mensajes sin comunicarse con Izipay.</summary>
[TestFixture]
public sealed class IzipaySignatureTests
{
    /// <summary>Acepta el vector HMAC-SHA256 conocido y rechaza alteraciones del texto y de la clave.</summary>
    [Test]
    public void Valid_signature_and_rejects_alterations()
    {
        const string signature = "97yD9DBThCSxMpjmqm+xQ+9NWaFJRhdZl0edvC0aPNg=";
        const string payload = "The quick brown fox jumps over the lazy dog";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(IzipaySignature.Verify(payload, signature, "key"), Is.True);
            Assert.That(IzipaySignature.Verify(payload + " ", signature, "key"), Is.False);
            Assert.That(IzipaySignature.Verify(payload, signature, "other-password"), Is.False);
            Assert.That(IzipaySignature.Verify(payload, new string('A', 44), "key"), Is.False);
            Assert.That(IzipaySignature.Verify(payload, "invalid", "key"), Is.False);
            Assert.That(IzipaySignature.Verify(payload, signature, null), Is.False);
        }
    }

    /// <summary>Una firma válida no autoriza una orden de otra transacción, comercio o importe.</summary>
    [Test]
    public void Correlates_the_data_of_payload_signed()
    {
        const string password = "fake-key";
        const string payload = "{\"code\":\"00\",\"transactionId\":\"transaccion-1\",\"response\":{\"merchant\":{\"merchantCode\":\"comercio-1\"},\"order\":[{\"orderNumber\":\"orden-1\",\"currency\":\"PEN\",\"amount\":\"39.00\"}]}}";
        var signature = Convert.ToBase64String(HMACSHA256.HashData(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(payload)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(IzipaySignature.MatchesWithOperation(payload, signature, password, "transaccion-1", "comercio-1", "orden-1", "PEN", 39m), Is.True);
            Assert.That(IzipaySignature.MatchesWithOperation(payload, signature, password, "otra", "comercio-1", "orden-1", "PEN", 39m), Is.False);
            Assert.That(IzipaySignature.MatchesWithOperation(payload, signature, password, "transaccion-1", "otro", "orden-1", "PEN", 39m), Is.False);
            Assert.That(IzipaySignature.MatchesWithOperation(payload, signature, password, "transaccion-1", "comercio-1", "otra", "PEN", 39m), Is.False);
            Assert.That(IzipaySignature.MatchesWithOperation(payload, signature, password, "transaccion-1", "comercio-1", "orden-1", "USD", 39m), Is.False);
            Assert.That(IzipaySignature.MatchesWithOperation(payload, signature, password, "transaccion-1", "comercio-1", "orden-1", "PEN", 40m), Is.False);
            Assert.That(IzipaySignature.MatchesWithOperation(payload + " ", signature, password, "transaccion-1", "comercio-1", "orden-1", "PEN", 39m), Is.False);
        }
        var duplicate = payload.Replace("\"amount\":\"39.00\"", "\"amount\":\"100.00\",\"amount\":\"39.00\"");
        var duplicateSignature = Convert.ToBase64String(HMACSHA256.HashData(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(duplicate)));
        Assert.That(IzipaySignature.MatchesWithOperation(duplicate, duplicateSignature, password, "transaccion-1", "comercio-1", "orden-1", "PEN", 39m), Is.False);
    }
}