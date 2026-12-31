using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Observabilidad;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Comprobación de los servicios externos (sin conectarse a internet): qué se consulta, cómo se interpreta la respuesta
/// y que el resultado se reutiliza desde la caché.
/// </summary>
[TestFixture]
public class VerificadorServiciosExternosTests
{
    /// <summary>Servidor falso: responde 503 a SUNAT producción, falla la conexión con Culqi y responde 200 al resto.</summary>
    private sealed class ServidorFalso : HttpMessageHandler
    {
        /// <summary>Direcciones consultadas, en el orden en que llegaron.</summary>
        public List<string> Consultas { get; } = [];

        /// <summary>Responde según la dirección consultada.</summary>
        /// <param name="request">Petición recibida.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>La respuesta simulada.</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri.ToString();
            lock (Consultas)
            {
                Consultas.Add(url);
            }

            if (url.Contains("culqi", StringComparison.Ordinal))
            {
                throw new HttpRequestException("Sin conexión.");
            }

            var estado = url.Contains("e-factura", StringComparison.Ordinal) ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK;
            return Task.FromResult(new HttpResponseMessage(estado));
        }
    }

    /// <summary>Fábrica de clientes HTTP que usa el servidor falso.</summary>
    private sealed class FabricaFalsa(HttpMessageHandler manejador) : IHttpClientFactory
    {
        /// <summary>Crea un cliente que no libera el manejador compartido.</summary>
        /// <param name="name">Nombre del cliente.</param>
        /// <returns>El cliente.</returns>
        public HttpClient CreateClient(string name)
        {
            return new HttpClient(manejador, disposeHandler: false);
        }
    }

    /// <summary>Crea el verificador con la configuración indicada.</summary>
    /// <param name="servidor">Servidor falso.</param>
    /// <param name="valores">Configuración.</param>
    /// <returns>El verificador.</returns>
    private static VerificadorServiciosExternos Crear(ServidorFalso servidor, Dictionary<string, string> valores)
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
        return new VerificadorServiciosExternos(new FabricaFalsa(servidor), new MemoryCache(new MemoryCacheOptions()), configuracion, TimeProvider.System, NullLogger<VerificadorServiciosExternos>.Instance);
    }

    /// <summary>
    /// SUNAT, Culqi y la consulta de documentos activos; Izipay apagado pero con dirección; el correo por Azure con
    /// cadena de conexión (sin endpoint suelto).
    /// </summary>
    private static Dictionary<string, string> Configuracion()
    {
        return new Dictionary<string, string>
        {
            ["Sunat:UrlBeta"] = "https://e-beta.sunat.gob.pe/ol-ti-itcpfegem-beta/billService",
            ["Sunat:UrlProduccion"] = "https://e-factura.sunat.gob.pe/ol-ti-itcpfegem/billService",
            ["Sunat:Gre:UrlServicio"] = "https://api-cpe.sunat.gob.pe",
            ["Pagos:Izipay:Habilitado"] = "false",
            ["Pagos:Izipay:UrlSesion"] = "https://sandbox-api-pw.izipay.pe/security/v1/Token/Generate",
            ["Pagos:Culqi:Habilitado"] = "true",
            ["Pagos:Culqi:UrlBase"] = "https://api.culqi.com/",
            ["Correo:Transporte"] = "Azure",
            ["Correo:Azure:CadenaConexion"] = "endpoint=https://acs-prueba.communication.azure.com/;accesskey=clave-de-prueba",
            ["ConsultaDocumentos:UrlBase"] = "https://api.decolecta.com/",
            ["ConsultaDocumentos:Token"] = "token-de-prueba"
        };
    }

    /// <summary>
    /// Cada servicio queda OK o NO_DISPONIBLE (5xx o sin conexión), con <c>habilitado</c> según su uso en el ambiente;
    /// SIN_CONFIGURAR solo si no tiene dirección. A SUNAT se le pide el WSDL y al resto solo su raíz, sin credenciales.
    /// </summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task Informa_el_estado_de_cada_servicio_sin_tocar_operaciones()
    {
        var servidor = new ServidorFalso();
        var resultado = await Crear(servidor, Configuracion()).VerificarAsync();
        var estados = resultado.Servicios.ToDictionary(s => s.Nombre, s => s.Estado);
        var habilitados = resultado.Servicios.ToDictionary(s => s.Nombre, s => s.Habilitado);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Servicios.Select(s => s.Nombre), Is.EqualTo(["sunatBeta", "sunatProduccion", "sunatGre", "izipay", "culqi", "correo", "consultaDocumentos"]));
            Assert.That(estados["sunatBeta"], Is.EqualTo(ServicioExternoVerificado.Disponible));
            Assert.That(estados["sunatProduccion"], Is.EqualTo(ServicioExternoVerificado.NoDisponible));
            Assert.That(estados["sunatGre"], Is.EqualTo(ServicioExternoVerificado.Disponible));
            Assert.That(estados["izipay"], Is.EqualTo(ServicioExternoVerificado.Disponible), "Apagado, pero con dirección: se comprueba.");
            Assert.That(habilitados["izipay"], Is.False);
            Assert.That(estados["culqi"], Is.EqualTo(ServicioExternoVerificado.NoDisponible));
            Assert.That(habilitados["culqi"], Is.True);
            Assert.That(estados["correo"], Is.EqualTo(ServicioExternoVerificado.Disponible));
            Assert.That(habilitados["correo"], Is.True);
            Assert.That(estados["consultaDocumentos"], Is.EqualTo(ServicioExternoVerificado.Disponible));
            Assert.That(servidor.Consultas, Does.Contain("https://e-beta.sunat.gob.pe/ol-ti-itcpfegem-beta/billService?wsdl"));
            Assert.That(servidor.Consultas, Does.Contain("https://api.decolecta.com/"));
            Assert.That(servidor.Consultas, Does.Contain("https://acs-prueba.communication.azure.com/"), "Del correo solo se toma la dirección.");
            Assert.That(servidor.Consultas.Any(url => url.Contains("clave-de-prueba", StringComparison.Ordinal)), Is.False, "La clave de acceso nunca se envía.");
        }
    }

    /// <summary>Dentro del minuto de caché no se vuelve a consultar a los proveedores.</summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task Reutiliza_la_comprobacion_desde_la_cache()
    {
        var servidor = new ServidorFalso();
        var verificador = Crear(servidor, Configuracion());

        var primera = await verificador.VerificarAsync();
        var consultas = servidor.Consultas.Count;
        var segunda = await verificador.VerificarAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(servidor.Consultas, Has.Count.EqualTo(consultas));
            Assert.That(segunda.VerificadoUtc, Is.EqualTo(primera.VerificadoUtc));
        }
    }
}