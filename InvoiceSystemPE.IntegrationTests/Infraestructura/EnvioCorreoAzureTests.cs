using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Infrastructure.Correo;
using Microsoft.Extensions.Configuration;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Transporte de correo con Azure Communication Services: validación de la configuración y armado del mensaje (sin
/// conectarse al servicio).
/// </summary>
[TestFixture]
public class EnvioCorreoAzureTests
{
    private static IConfiguration Configuracion(params (string Clave, string Valor)[] valores)
    {
        var datos = new Dictionary<string, string>
        {
            ["Correo:Transporte"] = "Azure",
            ["Correo:Remitente"] = "no-responder@notificaciones.ejemplo.pe",
            ["Correo:NombreRemitente"] = "InvoiceSystem",
            ["Correo:UrlAplicacion"] = "https://app.ejemplo.pe"
        };
        foreach (var (clave, valor) in valores)
        {
            datos[clave] = valor;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(datos).Build();
    }

    /// <summary>Sin endpoint ni cadena de conexión la aplicación no arranca con el transporte Azure.</summary>
    [Test]
    public void Exige_endpoint_https_o_cadena_de_conexion()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<InvalidOperationException>(() => OpcionesEnvioCorreo.Crear(Configuracion(), esDesarrollo: false));
            Assert.Throws<InvalidOperationException>(() => OpcionesEnvioCorreo.Crear(Configuracion(("Correo:Azure:Endpoint", "http://recurso.communication.azure.com")), esDesarrollo: false));
            Assert.That(OpcionesEnvioCorreo.Crear(Configuracion(("Correo:Azure:Endpoint", "https://recurso.communication.azure.com")), esDesarrollo: false).Azure.Endpoint, Is.EqualTo("https://recurso.communication.azure.com"));
            Assert.That(OpcionesEnvioCorreo.Crear(Configuracion(("Correo:Azure:CadenaConexion", "endpoint=https://recurso.communication.azure.com/;accesskey=eA==")), esDesarrollo: false).Transporte, Is.EqualTo(TransporteCorreo.Azure));
        }
    }

    /// <summary>Con el transporte Azure también se exige el remitente del dominio verificado.</summary>
    [Test]
    public void Exige_remitente()
    {
        var configuracion = Configuracion(("Correo:Remitente", ""), ("Correo:Azure:Endpoint", "https://recurso.communication.azure.com"));

        Assert.Throws<InvalidOperationException>(() => OpcionesEnvioCorreo.Crear(configuracion, esDesarrollo: false));
    }

    /// <summary>El mensaje lleva remitente, destinatario, asunto, HTML, texto plano y adjuntos sin rutas.</summary>
    [Test]
    public void Arma_el_mensaje_con_html_texto_y_adjuntos()
    {
        var correo = new CorreoSaliente("cliente@ejemplo.pe", "Confirma tu correo", "<p>123456</p>", "123456",
            [new AdjuntoCorreo("carpeta/F001-122.pdf", "application/pdf", [1, 2, 3])], "codigo");

        var mensaje = EnvioCorreoAzure.CrearMensaje(correo, "no-responder@notificaciones.ejemplo.pe");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mensaje.SenderAddress, Is.EqualTo("no-responder@notificaciones.ejemplo.pe"));
            Assert.That(mensaje.Recipients.To.Single().Address, Is.EqualTo("cliente@ejemplo.pe"));
            Assert.That(mensaje.Content.Subject, Is.EqualTo("Confirma tu correo"));
            Assert.That(mensaje.Content.Html, Is.EqualTo("<p>123456</p>"));
            Assert.That(mensaje.Content.PlainText, Is.EqualTo("123456"));
            Assert.That(mensaje.Attachments.Single().Name, Is.EqualTo("F001-122.pdf"));
            Assert.That(mensaje.Attachments.Single().ContentType, Is.EqualTo("application/pdf"));
            Assert.That(mensaje.Attachments.Single().Content.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3 }));
        }
    }
}