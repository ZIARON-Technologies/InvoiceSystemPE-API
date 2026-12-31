using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat;
using InvoiceSystemPE.Sunat.Client;
using InvoiceSystemPE.Sunat.Packaging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;

namespace InvoiceSystemPE.UnitTests.Envio;

/// <summary>
/// El envío completo con un servidor SOAP simulado (no se conecta a SUNAT).
/// </summary>
[TestFixture]
public class ServicioSunatTests
{
    private const string UrlBeta = "https://sunat-pruebas.local/billService";
    private const string UrlProduccion = "https://sunat-produccion.local/billService";

    /// <summary>
    /// Almacena el estado asociado a Documento.
    /// </summary>
    private static readonly DocumentoFirmado Documento = new("20123456789-01-F001-1", Encoding.UTF8.GetBytes("<Invoice/>"), "hash");

    /// <summary>
    /// Almacena el estado asociado a Credenciales.
    /// </summary>
    private static readonly CredencialesSunat Credenciales = new("MODDATOS", "MODDATOS", null);

    /// <summary>
    /// Servidor simulado: guarda la última petición y responde lo que la prueba indique.
    /// </summary>
    private sealed class ServidorFalso(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public HttpRequestMessage Peticion { get; private set; }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public string Cuerpo { get; private set; }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="request">Datos enviados en la solicitud.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Peticion = request;
            Cuerpo = await request.Content.ReadAsStringAsync(cancellationToken);

            return responder(request);
        }
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="responder">Valor de entrada 'responder'.</param>
    /// <param name="segundos">Valor de entrada 'segundos'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (ServicioSunat Servicio, ServidorFalso Servidor) Crear(Func<HttpRequestMessage, HttpResponseMessage> responder, int segundos = 60)
    {
        var servidor = new ServidorFalso(responder);
        var opciones = Options.Create(new OpcionesSunat { SegundosEspera = segundos, UrlBeta = UrlBeta, UrlProduccion = UrlProduccion });
        var cliente = new ClienteSoapSunat(new HttpClient(servidor), opciones, NullLogger<ClienteSoapSunat>.Instance);

        return (new ServicioSunat(cliente, opciones, NullLogger<ServicioSunat>.Instance), servidor);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuerpo">Valor de entrada 'cuerpo'.</param>
    /// <param name="estado">Valor de entrada 'estado'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static HttpResponseMessage Xml(string cuerpo, HttpStatusCode estado = HttpStatusCode.OK)
    {
        return new(estado)
        {
            Content = new StringContent(cuerpo, Encoding.UTF8, "text/xml")
        };
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Aceptado_guarda_el_CDR_y_envia_a_beta_con_el_usuario_RUC_mas_SOL()
    {
        var cdr = DatosPrueba.CdrEnZip(DatosPrueba.Cdr(0, "La Factura numero F001-1, ha sido aceptada"));
        var (servicio, servidor) = Crear(_ => Xml(DatosPrueba.RespuestaSendBill(cdr)));

        var respuesta = await servicio.EnviarComprobanteAsync(DatosPrueba.Empresa(), Documento, Credenciales);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.Resultado, Is.EqualTo(ResultadoEnvio.Aceptado));
            Assert.That(respuesta.Codigo, Is.EqualTo("0"));
            Assert.That(respuesta.Cdr, Is.Not.Null);
            Assert.That(servidor.Peticion.RequestUri.ToString(), Is.EqualTo(UrlBeta));
            Assert.That(servidor.Peticion.Headers.GetValues("SOAPAction").Single(), Is.EqualTo("\"urn:sendBill\""));
            Assert.That(servidor.Cuerpo, Does.Contain("<wsse:Username>20123456789MODDATOS</wsse:Username>"));
            Assert.That(servidor.Cuerpo, Does.Contain("<fileName>20123456789-01-F001-1.zip</fileName>"));
        }

        // El ZIP enviado contiene el XML con el mismo nombre.
        var base64 = servidor.Cuerpo.Split("<contentFile>")[1].Split("</contentFile>")[0];
        Assert.That(ArchivoZip.ExtraerXml(Convert.FromBase64String(base64)).Value.Nombre, Is.EqualTo("20123456789-01-F001-1.xml"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Con_observaciones_queda_aceptado_con_observaciones()
    {
        var cdr = DatosPrueba.CdrEnZip(DatosPrueba.Cdr(0, "La Factura numero F001-1, ha sido aceptada", "4252 - Observación de prueba"));
        var (servicio, _) = Crear(_ => Xml(DatosPrueba.RespuestaSendBill(cdr)));

        var respuesta = await servicio.EnviarComprobanteAsync(DatosPrueba.Empresa(), Documento, Credenciales);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.Resultado, Is.EqualTo(ResultadoEnvio.AceptadoConObservaciones));
            Assert.That(respuesta.Observaciones.Single().Codigo, Is.EqualTo("4252"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Un_CDR_de_rechazo_queda_rechazado()
    {
        var cdr = DatosPrueba.CdrEnZip(DatosPrueba.Cdr(2800, "El dato ingresado en el tipo de documento de identidad del receptor no esta permitido."));
        var (servicio, _) = Crear(_ => Xml(DatosPrueba.RespuestaSendBill(cdr)));

        var respuesta = await servicio.EnviarComprobanteAsync(DatosPrueba.Empresa(), Documento, Credenciales);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.Resultado, Is.EqualTo(ResultadoEnvio.Rechazado));
            Assert.That(respuesta.Codigo, Is.EqualTo("2800"));
            Assert.That(respuesta.Mensaje, Does.Contain("factura, el cliente debe tener RUC"));
            Assert.That(respuesta.Cdr, Is.Not.Null);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Una_falla_de_credenciales_no_se_reintenta_y_una_de_rechazo_queda_rechazada()
    {
        var (credenciales, _) = Crear(_ => Xml(DatosPrueba.Falla("soap-env:Client.0102", "Usuario o contrasena incorrectos"), HttpStatusCode.InternalServerError));
        var (rechazo, _) = Crear(_ => Xml(DatosPrueba.Falla("soap-env:Client.3244", "Debe consignar la informacion del tipo de transaccion"), HttpStatusCode.InternalServerError));

        var sinAcceso = await credenciales.EnviarComprobanteAsync(DatosPrueba.Empresa(), Documento, Credenciales);
        var rechazado = await rechazo.EnviarComprobanteAsync(DatosPrueba.Empresa(), Documento, Credenciales);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinAcceso.Resultado, Is.EqualTo(ResultadoEnvio.NoRecibido));
            Assert.That(sinAcceso.Mensaje, Does.Contain("clave SOL"));
            Assert.That(rechazado.Resultado, Is.EqualTo(ResultadoEnvio.Rechazado));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Sin_conexion_o_sin_respuesta_es_un_error_temporal()
    {
        var (caido, _) = Crear(_ => throw new HttpRequestException("No such host is known."));
        var (html, _) = Crear(_ => Xml("<html>503</html>", HttpStatusCode.ServiceUnavailable));

        var sinConexion = await caido.EnviarComprobanteAsync(DatosPrueba.Empresa(), Documento, Credenciales);
        var sinServicio = await html.EnviarComprobanteAsync(DatosPrueba.Empresa(), Documento, Credenciales);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sinConexion.Resultado, Is.EqualTo(ResultadoEnvio.ErrorTemporal));
            Assert.That(sinConexion.MensajeSunat, Does.Contain("No such host"));
            Assert.That(sinServicio.Resultado, Is.EqualTo(ResultadoEnvio.ErrorTemporal));
            Assert.That(sinServicio.MensajeSunat, Does.Contain("HTTP 503"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task En_produccion_usa_el_servicio_de_produccion_y_por_OSE_exige_su_direccion()
    {
        var cdr = DatosPrueba.CdrEnZip(DatosPrueba.Cdr(0, "ok"));
        var (servicio, servidor) = Crear(_ => Xml(DatosPrueba.RespuestaSendBill(cdr)));
        var produccion = DatosPrueba.Empresa();
        produccion.Ambiente = AmbienteSunat.Produccion;
        var ose = DatosPrueba.Empresa();
        ose.ModoEnvio = ModoEnvio.Ose;

        await servicio.EnviarComprobanteAsync(produccion, Documento, Credenciales);
        var sinOse = await servicio.EnviarComprobanteAsync(ose, Documento, Credenciales);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(servidor.Peticion.RequestUri.ToString(), Is.EqualTo(UrlProduccion));
            Assert.That(sinOse.Resultado, Is.EqualTo(ResultadoEnvio.NoRecibido));
        }
    }
}