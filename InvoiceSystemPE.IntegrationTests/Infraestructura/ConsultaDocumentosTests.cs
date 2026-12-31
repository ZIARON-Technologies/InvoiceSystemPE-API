using InvoiceSystemPE.Infrastructure.ConsultaDocumentos;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Lectura de las respuestas del servicio de consulta de RUC y DNI (sin conectarse a internet).
/// </summary>
[TestFixture]
public class ConsultaDocumentosTests
{
    private sealed class ServidorFalso(HttpStatusCode estado, string cuerpo) : HttpMessageHandler
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public int Llamadas { get; private set; }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public HttpRequestMessage Ultima { get; private set; }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="request">Valor de entrada 'request'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Llamadas++;
            Ultima = request;

            return Task.FromResult(new HttpResponseMessage(estado) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") });
        }
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="token">Valor de entrada 'token'.</param>
    /// <param name="estado">Valor de entrada 'estado'.</param>
    /// <param name="cuerpo">Valor de entrada 'cuerpo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static (ConsultaDocumentosDecolecta Consulta, ServidorFalso Servidor) Crear(string token, HttpStatusCode estado = HttpStatusCode.OK, string cuerpo = "{}")
    {
        var servidor = new ServidorFalso(estado, cuerpo);
        var consulta = new ConsultaDocumentosDecolecta(new HttpClient(servidor), Options.Create(new OpcionesConsultaDocumentos { Token = token, UrlBase = "https://api.decolecta.com/", RutaRucBasico = "v1/sunat/ruc", RutaDni = "v1/reniec/dni", SegundosEspera = 10, HorasCache = 1 }),
            new MemoryCache(new MemoryCacheOptions()), NullLogger<ConsultaDocumentosDecolecta>.Instance);

        return (consulta, servidor);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Lee_el_RUC_en_formato_snake_case_y_camelCase()
    {
        const string nuevo = """{"razon_social":"EMPRESA PRUEBA S.A.C.","numero_documento":"20600012348","estado":"ACTIVO","condicion":"HABIDO","direccion":"AV. LIMA 123"}""";
        const string anterior = """{"razonSocial":"EMPRESA PRUEBA S.A.C.","direccion":"-"}""";

        var a = ConsultaDocumentosDecolecta.Leer(nuevo, "6");
        var b = ConsultaDocumentosDecolecta.Leer(anterior, "6");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(a, Is.EqualTo(new InvoiceSystemPE.Domain.Interfaces.DatosDocumento("EMPRESA PRUEBA S.A.C.", "AV. LIMA 123", "ACTIVO", "HABIDO")));
            Assert.That(b.Nombre, Is.EqualTo("EMPRESA PRUEBA S.A.C."));
            Assert.That(b.Direccion, Is.Null, "Un guion no es una dirección.");
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Lee_el_DNI_completo_o_por_partes()
    {
        const string completo = """{"full_name":"QUISPE ROJAS ANA","document_number":"45678912"}""";
        const string partes = """{"first_name":"ANA","first_last_name":"QUISPE","second_last_name":"ROJAS"}""";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ConsultaDocumentosDecolecta.Leer(completo, "1").Nombre, Is.EqualTo("QUISPE ROJAS ANA"));
            Assert.That(ConsultaDocumentosDecolecta.Leer(partes, "1").Nombre, Is.EqualTo("ANA QUISPE ROJAS"));
            Assert.That(ConsultaDocumentosDecolecta.Leer("{}", "1"), Is.Null);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Sin_token_no_consulta_y_con_token_recuerda_la_respuesta()
    {
        var (sinToken, servidorSinToken) = Crear(null);
        var (conToken, servidor) = Crear("token-de-prueba", cuerpo: """{"razon_social":"EMPRESA PRUEBA S.A.C."}""");

        var nada = await sinToken.ConsultarAsync("6", "20600012348");
        var primera = await conToken.ConsultarAsync("6", "20600012348");
        var segunda = await conToken.ConsultarAsync("6", "20600012348");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(nada, Is.Null);
            Assert.That(servidorSinToken.Llamadas, Is.Zero);
            Assert.That(primera.Nombre, Is.EqualTo("EMPRESA PRUEBA S.A.C."));
            Assert.That(segunda, Is.EqualTo(primera));
            Assert.That(servidor.Llamadas, Is.EqualTo(1), "La segunda vez sale de la memoria.");
            Assert.That(servidor.Ultima.RequestUri.ToString(), Is.EqualTo("https://api.decolecta.com/v1/sunat/ruc?numero=20600012348"));
            Assert.That(servidor.Ultima.Headers.Authorization?.ToString(), Is.EqualTo("Bearer token-de-prueba"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Un_error_del_servicio_no_rompe_nada()
    {
        var (consulta, _) = Crear("token", HttpStatusCode.TooManyRequests, "límite");
        var (noExiste, _) = Crear("token", HttpStatusCode.NotFound, "{}");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await consulta.ConsultarAsync("6", "20600012348"), Is.Null);
            Assert.That(await noExiste.ConsultarAsync("1", "45678912"), Is.Null);
            Assert.That(await consulta.ConsultarAsync("4", "ABC123"), Is.Null, "Carné y pasaporte no se consultan.");
        }
    }
}