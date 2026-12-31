using InvoiceSystemPE.Infrastructure.Pagos;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Verifica la firma de mensajes sin comunicarse con Izipay.</summary>
[TestFixture]
public sealed class FirmaIzipayTests
{
    /// <summary>Acepta el vector HMAC-SHA256 conocido y rechaza alteraciones del texto y de la clave.</summary>
    [Test]
    public void Valida_firma_y_rechaza_alteraciones()
    {
        const string firma = "97yD9DBThCSxMpjmqm+xQ+9NWaFJRhdZl0edvC0aPNg=";
        const string payload = "The quick brown fox jumps over the lazy dog";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(FirmaIzipay.Verificar(payload, firma, "key"), Is.True);
            Assert.That(FirmaIzipay.Verificar(payload + " ", firma, "key"), Is.False);
            Assert.That(FirmaIzipay.Verificar(payload, firma, "otra-clave"), Is.False);
            Assert.That(FirmaIzipay.Verificar(payload, new string('A', 44), "key"), Is.False);
            Assert.That(FirmaIzipay.Verificar(payload, "invalid", "key"), Is.False);
            Assert.That(FirmaIzipay.Verificar(payload, firma, null), Is.False);
        }
    }

    /// <summary>Una firma válida no autoriza una orden de otra transacción, comercio o importe.</summary>
    [Test]
    public void Correlaciona_los_datos_del_payload_firmado()
    {
        const string clave = "clave-ficticia";
        const string payload = "{\"code\":\"00\",\"transactionId\":\"transaccion-1\",\"response\":{\"merchant\":{\"merchantCode\":\"comercio-1\"},\"order\":[{\"orderNumber\":\"orden-1\",\"currency\":\"PEN\",\"amount\":\"39.00\"}]}}";
        var firma = Convert.ToBase64String(HMACSHA256.HashData(Encoding.UTF8.GetBytes(clave), Encoding.UTF8.GetBytes(payload)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(FirmaIzipay.CoincideConOperacion(payload, firma, clave, "transaccion-1", "comercio-1", "orden-1", "PEN", 39m), Is.True);
            Assert.That(FirmaIzipay.CoincideConOperacion(payload, firma, clave, "otra", "comercio-1", "orden-1", "PEN", 39m), Is.False);
            Assert.That(FirmaIzipay.CoincideConOperacion(payload, firma, clave, "transaccion-1", "otro", "orden-1", "PEN", 39m), Is.False);
            Assert.That(FirmaIzipay.CoincideConOperacion(payload, firma, clave, "transaccion-1", "comercio-1", "otra", "PEN", 39m), Is.False);
            Assert.That(FirmaIzipay.CoincideConOperacion(payload, firma, clave, "transaccion-1", "comercio-1", "orden-1", "USD", 39m), Is.False);
            Assert.That(FirmaIzipay.CoincideConOperacion(payload, firma, clave, "transaccion-1", "comercio-1", "orden-1", "PEN", 40m), Is.False);
            Assert.That(FirmaIzipay.CoincideConOperacion(payload + " ", firma, clave, "transaccion-1", "comercio-1", "orden-1", "PEN", 39m), Is.False);
        }
        var duplicado = payload.Replace("\"amount\":\"39.00\"", "\"amount\":\"100.00\",\"amount\":\"39.00\"");
        var firmaDuplicado = Convert.ToBase64String(HMACSHA256.HashData(Encoding.UTF8.GetBytes(clave), Encoding.UTF8.GetBytes(duplicado)));
        Assert.That(FirmaIzipay.CoincideConOperacion(duplicado, firmaDuplicado, clave, "transaccion-1", "comercio-1", "orden-1", "PEN", 39m), Is.False);
    }
}