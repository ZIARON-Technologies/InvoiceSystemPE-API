using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat.Cdr;
using InvoiceSystemPE.Sunat.Client;
using InvoiceSystemPE.Sunat.Errores;
using InvoiceSystemPE.Sunat.Packaging;
using System.Text;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Envio;

/// <summary>
/// ZIP, sobre SOAP, CDR y códigos de retorno: cómo se arma lo que se envía y cómo se lee lo que vuelve.
/// </summary>
[TestFixture]
public class RespuestasSunatTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void El_ZIP_lleva_un_solo_XML_con_el_nombre_indicado()
    {
        var contenido = Encoding.UTF8.GetBytes("<Invoice/>");

        var zip = ArchivoZip.Comprimir("20123456789-01-F001-1.xml", contenido);
        var extraido = ArchivoZip.ExtraerXml(zip);

        Assert.That(extraido, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(extraido.Value.Nombre, Is.EqualTo("20123456789-01-F001-1.xml"));
            Assert.That(extraido.Value.Contenido, Is.EqualTo(contenido));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void El_sobre_SOAP_lleva_el_usuario_SOL_y_los_parametros_sin_espacio_de_nombres()
    {
        var sobre = ClienteSoapSunat.ArmarSobre("20123456789MODDATOS", "MODDATOS", "sendBill",
            [new XElement("fileName", "a.zip"), new XElement("contentFile", "QUJD")]);

        XNamespace wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";
        XNamespace ser = "http://service.sunat.gob.pe";
        var operacion = sobre.Descendants(ser + "sendBill").Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sobre.Descendants(wsse + "Username").Single().Value, Is.EqualTo("20123456789MODDATOS"));
            Assert.That(sobre.Descendants(wsse + "Password").Single().Value, Is.EqualTo("MODDATOS"));
            Assert.That(operacion.Element("fileName")?.Value, Is.EqualTo("a.zip"));
            Assert.That(operacion.Element("contentFile")?.Value, Is.EqualTo("QUJD"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="faultcode">Valor de entrada 'faultcode'.</param>
    /// <param name="faultstring">Valor de entrada 'faultstring'.</param>
    /// <param name="esperado">Valor de entrada 'esperado'.</param>
    [TestCase("soap-env:Client.0102", "Usuario o contrasena incorrectos", "0102")]
    [TestCase("soap-env:Client.2800", "El dato ingresado en el tipo de documento...", "2800")]
    [TestCase("soap-env:Server", "0100 - El sistema no puede responder su solicitud", "0100")]
    [TestCase("env:Client", "Error sin código", null)]
    public void Lee_el_codigo_de_una_falla_SOAP(string faultcode, string faultstring, string esperado)
    {
        var respuesta = ClienteSoapSunat.LeerRespuesta(DatosPrueba.Falla(faultcode, faultstring), "sendBill");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.EsFalla, Is.True);
            Assert.That(respuesta.CodigoFalla, Is.EqualTo(esperado));
            Assert.That(respuesta.MensajeFalla, Is.EqualTo(faultstring));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Lee_la_respuesta_correcta_de_sendBill()
    {
        var respuesta = ClienteSoapSunat.LeerRespuesta(DatosPrueba.RespuestaSendBill("UEsDBA=="), "sendBill");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.EsFalla, Is.False);
            Assert.That(respuesta.ErrorComunicacion, Is.Null);
            Assert.That(respuesta.Valor("applicationResponse"), Is.EqualTo("UEsDBA=="));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Una_respuesta_que_no_es_XML_es_un_error_de_comunicacion()
    {
        var respuesta = ClienteSoapSunat.LeerRespuesta("<html>Servicio no disponible", "sendBill");

        Assert.That(respuesta.ErrorComunicacion, Does.Contain("no es XML"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Lee_el_CDR_aceptado_con_observaciones()
    {
        var cdr = DatosPrueba.Cdr(0, "La Factura numero F001-1, ha sido aceptada", "4287 - El precio unitario de la operación que está informando difiere...", "4252 - El dato ingresado como atributo @listName es incorrecto.");

        var leido = LectorCdr.Leer(Encoding.UTF8.GetBytes(cdr));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(leido.CodigoRespuesta, Is.Zero);
            Assert.That(leido.Descripcion, Does.Contain("ha sido aceptada"));
            Assert.That(leido.Referencia, Is.EqualTo("F001-1"));
            Assert.That(leido.Observaciones.Select(o => o.Codigo), Is.EqualTo(["4287", "4252"]));
            Assert.That(leido.Observaciones[0].Mensaje, Does.StartWith("El precio unitario"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Un_XML_que_no_es_CDR_no_se_toma_como_aceptado()
    {
        Assert.That(() => LectorCdr.Leer(Encoding.UTF8.GetBytes("<Otro/>")), Throws.TypeOf<FormatException>());
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Tiene_la_lista_completa_de_codigos_de_retorno()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CodigosRetornoSunat.Cantidad, Is.GreaterThan(2000));
            Assert.That(CodigosRetornoSunat.Descripcion("100"), Does.StartWith("El sistema no puede responder"));
            Assert.That(CodigosRetornoSunat.Descripcion("2800"), Does.Contain("tipo de documento de identidad"));
            Assert.That(CodigosRetornoSunat.Descripcion("9999X"), Is.Null);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="esperado">Valor de entrada 'esperado'.</param>
    [TestCase("0100", ResultadoEnvio.ErrorTemporal)]
    [TestCase("0109", ResultadoEnvio.ErrorTemporal)]
    [TestCase("0140", ResultadoEnvio.ErrorTemporal)]
    [TestCase("0102", ResultadoEnvio.NoRecibido)]
    [TestCase("0151", ResultadoEnvio.NoRecibido)]
    [TestCase("1033", ResultadoEnvio.NoRecibido)]
    [TestCase("1032", ResultadoEnvio.Rechazado)]
    [TestCase("2800", ResultadoEnvio.Rechazado)]
    [TestCase("3244", ResultadoEnvio.Rechazado)]
    [TestCase("4287", ResultadoEnvio.AceptadoConObservaciones)]
    [TestCase(null, ResultadoEnvio.ErrorTemporal)]
    public void Clasifica_los_codigos_por_rango(string codigo, ResultadoEnvio esperado)
    {
        Assert.That(CodigosRetornoSunat.Clasificar(codigo), Is.EqualTo(esperado));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Los_mensajes_dicen_que_hacer()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CodigosRetornoSunat.MensajeParaUsuario("0102", null), Does.Contain("clave SOL"));
            Assert.That(CodigosRetornoSunat.MensajeParaUsuario("3244", null), Is.EqualTo("SUNAT: Debe consignar la informacion del tipo de transaccion del comprobante (código 3244)."));
            Assert.That(CodigosRetornoSunat.MensajeParaUsuario(null, "algo pasó"), Is.EqualTo("Algo pasó"));
        }
    }
}