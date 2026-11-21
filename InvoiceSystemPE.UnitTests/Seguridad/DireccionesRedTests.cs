using System.Net;

using InvoiceSystemPE.Common.Seguridad;

namespace InvoiceSystemPE.UnitTests.Seguridad;

/// <summary>
/// Solo se permiten conexiones salientes a direcciones públicas (protección contra SSRF en webhooks).
/// </summary>
[TestFixture]
public class DireccionesRedTests
{
    /// <summary>Redes internas, metadatos de la nube, CGNAT, multicast y reservadas no son públicas.</summary>
    /// <param name="ip">Dirección.</param>
    [TestCase("127.0.0.1")]
    [TestCase("0.0.0.0")]
    [TestCase("10.1.2.3")]
    [TestCase("100.64.0.1")]
    [TestCase("169.254.169.254")]
    [TestCase("172.16.0.1")]
    [TestCase("172.31.255.255")]
    [TestCase("192.168.1.1")]
    [TestCase("198.18.0.1")]
    [TestCase("224.0.0.1")]
    [TestCase("255.255.255.255")]
    [TestCase("::1")]
    [TestCase("::")]
    [TestCase("fe80::1")]
    [TestCase("fd00::1")]
    [TestCase("ff02::1")]
    [TestCase("::ffff:127.0.0.1")]
    [TestCase("::ffff:169.254.169.254")]
    [TestCase("2001:db8::1")]
    public void Bloquea_direcciones_que_no_son_de_internet(string ip)
    {
        Assert.That(DireccionesRed.EsPublica(IPAddress.Parse(ip)), Is.False);
    }

    /// <summary>Direcciones de internet.</summary>
    /// <param name="ip">Dirección.</param>
    [TestCase("8.8.8.8")]
    [TestCase("172.32.0.1")]
    [TestCase("100.128.0.1")]
    [TestCase("190.81.0.1")]
    [TestCase("2606:4700:4700::1111")]
    public void Permite_direcciones_publicas(string ip)
    {
        Assert.That(DireccionesRed.EsPublica(IPAddress.Parse(ip)), Is.True);
    }

    /// <summary>Al guardar una URL se rechazan las IPs internas escritas y los nombres locales.</summary>
    /// <param name="host">Nombre o IP.</param>
    /// <param name="esperado">Si es aceptable.</param>
    [TestCase("localhost", false)]
    [TestCase("api.localhost", false)]
    [TestCase("servidor.internal", false)]
    [TestCase("impresora.local", false)]
    [TestCase("intranet", false)]
    [TestCase("169.254.169.254", false)]
    [TestCase("[::1]", false)]
    [TestCase("[::ffff:127.0.0.1]", false)]
    [TestCase("hooks.miempresa.pe", true)]
    [TestCase("8.8.8.8", true)]
    public void Revisa_el_nombre_de_la_url(string host, bool esperado)
    {
        Assert.That(DireccionesRed.EsHostPublico(host), Is.EqualTo(esperado));
    }
}