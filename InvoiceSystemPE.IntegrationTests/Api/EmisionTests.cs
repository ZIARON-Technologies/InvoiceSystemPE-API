using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;
using InvoiceSystemPE.Sunat.Signing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>
/// Emisión de punta a punta con la API en memoria: series, factura y boleta firmadas, numeración, idempotencia,
/// errores de envío, reenvío, descargas y el camino del Worker. SUNAT se simula con <see cref="SunatFalso"/>; el
/// resto (cálculo, validación con los catálogos cargados, firma con certificado de prueba y archivos) es el real.
/// Las pruebas comparten la empresa y la numeración de las series, así que corren en cadena con
/// <see cref="DependsOnTestAttribute"/> (<c>AllowFailure</c>: si una falla, las siguientes igual se ejecutan).
/// </summary>
[TestFixture]
public class EmisionTests
{

    /// <summary>
    /// Define el valor constante Clave.
    /// </summary>
    private const string Clave = "Factura2027";

    /// <summary>
    /// Define el valor constante RucCliente.
    /// </summary>
    private const string RucCliente = "20131312955";

    /// <summary>
    /// Series que deja creadas la primera prueba, en el orden en que se listan.
    /// </summary>
    private static readonly string[] SeriesCreadas = ["F001", "B001"];

    /// <summary>
    /// Resultado esperado al buscar la segunda factura por su número.
    /// </summary>
    private static readonly string[] ResultadoBusqueda = ["F001-00000002"];

    /// <summary>
    /// Almacena el estado asociado a _factory.
    /// </summary>
    private WebApplicationFactory<WebAPI.Program> _factory = null;

    /// <summary>
    /// Almacena el estado asociado a _carpeta.
    /// </summary>
    private string _carpeta = null;

    /// <summary>
    /// Almacena el estado asociado a _sunat.
    /// </summary>
    private SunatFalso _sunat = null;

    /// <summary>
    /// Almacena el estado asociado a _cliente.
    /// </summary>
    private HttpClient _cliente = null;

    /// <summary>
    /// SUNAT simulado: responde lo que indique la prueba (por defecto, aceptado con su CDR).
    /// </summary>
    private sealed class SunatFalso : IServicioSunat
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public Func<DocumentoFirmado, RespuestaSunat> Responder { get; set; } = Aceptado;

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        public List<string> Enviados { get; } = [];

        /// <summary>
        /// Parte pública del certificado con el que se firmó el último comprobante enviado (para verificar su firma).
        /// </summary>
        public X509Certificate2 UltimoCertificado { get; private set; }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="documento">Valor de entrada 'documento'.</param>
        /// <returns>El resultado de la operación.</returns>
        public static RespuestaSunat Aceptado(DocumentoFirmado documento)
        {
            return new(ResultadoEnvio.Aceptado, "0", "SUNAT aceptó el comprobante. Ya es válido y puedes entregarlo a tu cliente.", $"La Factura numero {documento.NombreArchivo}, ha sido aceptada", [], CdrDePrueba(documento.NombreArchivo), 120);
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="empresa">Valor de entrada 'empresa'.</param>
        /// <param name="documento">Valor de entrada 'documento'.</param>
        /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<RespuestaSunat> EnviarComprobanteAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(credenciales.UsuarioSol, Is.EqualTo("MODDATOS"), "En beta se usa el usuario de prueba de SUNAT.");
                Assert.That(FirmadorXml.EsFirmaValida(documento.Xml, credenciales.Certificado), Is.True, "Se envía el XML firmado.");
            }

            // Copia de la parte pública: el certificado de las credenciales se libera al terminar el envío.
            UltimoCertificado = X509CertificateLoader.LoadCertificate(credenciales.Certificado.RawData);
            Enviados.Add(documento.NombreArchivo);

            return Task.FromResult(Responder(documento));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="empresa">Valor de entrada 'empresa'.</param>
        /// <param name="documento">Valor de entrada 'documento'.</param>
        /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<RespuestaLoteSunat> EnviarLoteAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RespuestaLoteSunat(ResultadoEnvio.Aceptado, "TICKET-PRUEBA", "0", "SUNAT recibió el lote.", null, 1));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="empresa">Valor de entrada 'empresa'.</param>
        /// <param name="ticket">Valor de entrada 'ticket'.</param>
        /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<RespuestaLoteSunat> ConsultarTicketAsync(Empresa empresa, string ticket, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RespuestaLoteSunat(ResultadoEnvio.Aceptado, ticket, "0", "SUNAT aceptó el lote.", null, 1));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="empresa">Valor de entrada 'empresa'.</param>
        /// <param name="documento">Valor de entrada 'documento'.</param>
        /// <param name="credenciales">Valor de entrada 'credenciales'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<RespuestaSunat> ConsultarCdrAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Aceptado(documento));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="nombre">Valor de entrada 'nombre'.</param>
        /// <returns>El resultado de la operación.</returns>
        private static byte[] CdrDePrueba(string nombre)
        {
            using var memoria = new MemoryStream();
            using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
            {
                using var flujo = zip.CreateEntry($"R-{nombre}.xml").Open();
                flujo.Write("<ApplicationResponse/>"u8);
            }

            return memoria.ToArray();
        }
    }

    /// <summary>
    /// Padrón simulado: solo conoce un RUC (dado de baja, para ver el aviso) y un DNI.
    /// </summary>
    private sealed class PadronFalso : IConsultaDocumentos
    {

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
        /// <param name="numero">Valor de entrada 'numero'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        public Task<DatosDocumento> ConsultarAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default)
        {
            return Task.FromResult((tipoDocumento, numero) switch
            {
                ("6", "20600012348") => new DatosDocumento("DISTRIBUIDORA ANDINA S.A.C.", "AV. AREQUIPA 100 LIMA", "BAJA DE OFICIO", "HABIDO"),
                ("1", "45678912") => new DatosDocumento("ANA QUISPE ROJAS", null, null, null),
                _ => (DatosDocumento)null
            });
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [OneTimeSetUp]
    public async Task SetUp()
    {
        var baseDatos = $"emision-{Guid.NewGuid()}";
        _carpeta = Path.Combine(Path.GetTempPath(), $"isp-archivos-{Guid.NewGuid():N}");
        _sunat = new SunatFalso();
        _factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:CargarCatalogosAlIniciar", "false");
            builder.UseSetting("Almacenamiento:RutaLocal", _carpeta);
            // Credenciales ficticias exclusivas de la prueba: CI no depende de user-secrets ni de datos reales.
            builder.UseSetting("Sunat:Beta:UsuarioSol", "MODDATOS");
            builder.UseSetting("Sunat:Beta:ClaveSol", "MODDATOS");
            // Estas pruebas hacen muchas peticiones seguidas con el mismo usuario: se suben los límites.
            builder.UseSetting("RateLimit:SolicitudesGeneralesPorVentana", "10000");
            builder.UseSetting("RateLimit:OperacionesEmisionPorVentana", "10000");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(baseDatos));
                services.RemoveAll<IServicioSunat>();
                services.AddSingleton<IServicioSunat>(_sunat);
                services.RemoveAll<IConsultaDocumentos>();
                services.AddSingleton<IConsultaDocumentos, PadronFalso>();
            });
        });

        // Catálogos reales (el validador consulta los catálogos 07 y 51) y ubigeos.
        using (var scope = _factory.Services.CreateScope())
        {
            var servicios = scope.ServiceProvider;
            var db = servicios.GetRequiredService<AppDbContext>();
            db.Planes.Add(new Plan { Id = 1, Codigo = "PRUEBA", Nombre = "Prueba", Descripcion = "Plan de pruebas.", MaxEmpresas = 1, MaxUsuarios = 2, MaxComprobantesMes = 50, PermiteApi = true });
            await db.SaveChangesAsync();
            await servicios.GetRequiredService<ICatalogosInitializer>().CargarAsync();
        }

        _cliente = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        await _cliente.PostAsJsonAsync("/api/auth/registro", new
        {
            nombres = "Rosa",
            apellidoPaterno = "Torres",
            apellidoMaterno = "Prado",
            correo = "rosa@emision.pe",
            clave = Clave
        });
        var sesion = await Json(await _cliente.PostAsJsonAsync("/api/auth/iniciar-sesion", new
        {
            correo = "rosa@emision.pe",
            clave = Clave
        }));
        ConToken(sesion);
        var empresa = await Json(await _cliente.PostAsJsonAsync("/api/empresas", new
        {
            ruc = "20131312955",
            razonSocial = "Pollería El Buen Sabor S.A.C.",
            direccion = "Av. Larco 123",
            ubigeo = "150122"
        }));
        ConToken(await Json(await _cliente.PostAsJsonAsync("/api/auth/empresa", new
        {
            idPublico = empresa.GetProperty("idPublico").GetGuid()
        })));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [OneTimeTearDown]
    public void TearDown()
    {
        _cliente.Dispose();
        _factory.Dispose();
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [SetUp]
    public void ReiniciarSunat()
    {
        _sunat.Responder = SunatFalso.Aceptado;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="respuesta">Valor de entrada 'respuesta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static async Task<JsonElement> Json(HttpResponseMessage respuesta)
    {
        var contenido = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        return contenido.TryGetProperty("status", out var status) && status.ValueKind is JsonValueKind.True && contenido.TryGetProperty("value", out var valor)
            ? valor
            : contenido;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="respuesta">Valor de entrada 'respuesta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static JsonElement Errores(JsonElement respuesta)
    {
        return respuesta.TryGetProperty("metadata", out var metadata)
        ? metadata
        : respuesta.GetProperty("errors");
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="sesion">Valor de entrada 'sesion'.</param>
    private void ConToken(JsonElement sesion)
    {
        _cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.GetProperty("accessToken").GetString());
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="tipo">Valor de entrada 'tipo'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task CrearSerieSiFaltaAsync(string tipo, string codigo)
    {
        var series = await Json(await _cliente.GetAsync($"/api/series?tipoDocumento={tipo}"));
        if (series.EnumerateArray().All(s => s.GetProperty("codigo").GetString() != codigo))
        {
            Assert.That((await _cliente.PostAsJsonAsync("/api/series", new
            {
                tipoDocumento = tipo,
                codigo
            })).StatusCode, Is.EqualTo(HttpStatusCode.Created));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="enviarAhora">Valor de entrada 'enviarAhora'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static object Factura(string clave = null, bool enviarAhora = true)
    {
        return new
        {
            tipoDocumento = "01",
            serie = "F001",
            cliente = new
            {
                tipoDocumento = "6",
                numeroDocumento = RucCliente,
                nombre = "Cliente Uno S.A.C."
            },
            items = new[] { new { descripcion = "Pollo a la brasa", cantidad = 2, precioUnitario = 59.00 } },
            claveIdempotencia = clave,
            enviarAhora
        }
        ;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="esperado">Valor de entrada 'esperado'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<JsonElement> EmitirAsync(object datos, HttpStatusCode esperado = HttpStatusCode.Created)
    {
        var respuesta = await _cliente.PostAsJsonAsync("/api/comprobantes", datos);
        var cuerpo = await Json(respuesta);
        Assert.That(respuesta.StatusCode, Is.EqualTo(esperado), cuerpo.ToString());

        return cuerpo;
    }

    /// <summary>
    /// Un ítem nuevo crea su producto (con código automático) y las siguientes ventas lo reutilizan: la lista de
    /// productos muestra cuántas veces se vendió.
    /// </summary>
    [Test]
    public async Task Emitir_crea_el_producto_del_item_y_lo_reutiliza()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        var descripcion = $"Combo familiar {Guid.NewGuid():N}"[..24];
        object Venta() => new
        {
            tipoDocumento = "01",
            serie = "F001",
            cliente = new { tipoDocumento = "6", numeroDocumento = RucCliente, nombre = "Cliente Uno S.A.C." },
            items = new[] { new { descripcion, cantidad = 1, precioUnitario = 59.00 } },
            enviarAhora = false
        };
        await EmitirAsync(Venta());
        await EmitirAsync(Venta());

        var productos = await Json(await _cliente.GetAsync($"/api/productos?buscar={Uri.EscapeDataString(descripcion)}"));
        var producto = productos.GetProperty("items").EnumerateArray().Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(producto.GetProperty("codigo").GetString(), Does.StartWith("PRD-"));
            Assert.That(producto.GetProperty("precioUnitario").GetDecimal(), Is.EqualTo(59m));
            Assert.That(producto.GetProperty("ventas").GetInt32(), Is.EqualTo(2));
        }
    }

    /// <summary>
    /// Las notas de crédito no superan el saldo de la factura; con una nota vigente no se ofrece la baja, y una nota de
    /// crédito por anulación de la operación cierra la factura: ni baja ni más notas.
    /// </summary>
    [Test]
    public async Task Las_notas_respetan_el_saldo_y_la_anulacion_total_cierra_la_factura()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        await CrearSerieSiFaltaAsync("07", "FC01");
        await CrearSerieSiFaltaAsync("08", "FD01");
        var factura = await EmitirAsync(Factura());
        var id = factura.GetProperty("idPublico").GetGuid();
        object Nota(string tipo, string serie, string motivo, double importe) => new
        {
            tipoDocumento = tipo,
            serie,
            nota = new { documentoModificadoIdPublico = id, motivoCodigo = motivo, sustento = "PRUEBA DE NOTAS" },
            items = new[] { new { descripcion = "Ajuste", cantidad = 1, precioUnitario = importe } }
        };

        await EmitirAsync(Nota("07", "FC01", "04", 59.00));
        var excede = await EmitirAsync(Nota("07", "FC01", "04", 70.00), HttpStatusCode.BadRequest);
        var conNota = await Json(await _cliente.GetAsync($"/api/comprobantes/{id}"));
        await EmitirAsync(Nota("07", "FC01", "01", 59.00));
        var anulada = await Json(await _cliente.GetAsync($"/api/comprobantes/{id}"));
        var debito = await EmitirAsync(Nota("08", "FD01", "01", 10.00), HttpStatusCode.BadRequest);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(excede.ToString(), Does.Contain("supera el saldo"));
            Assert.That(conNota.GetProperty("acciones").GetProperty("puedeAnular").GetBoolean(), Is.False);
            Assert.That(conNota.GetProperty("acciones").GetProperty("saldoNotaCredito").GetDecimal(), Is.EqualTo(59m));
            Assert.That(anulada.GetProperty("acciones").GetProperty("puedeEmitirNotaCredito").GetBoolean(), Is.False);
            Assert.That(anulada.GetProperty("acciones").GetProperty("puedeEmitirNotaDebito").GetBoolean(), Is.False);
            Assert.That(debito.ToString(), Does.Contain("anulado con una nota de crédito"));
        }
    }

    /// <summary>
    /// Descuento por ítem en importe con IGV: el total baja exactamente lo descontado, el detalle muestra el precio de
    /// lista y el descuento, y un descuento igual al importe del ítem se rechaza en su campo.
    /// </summary>
    [Test]
    public async Task El_descuento_por_monto_baja_el_total_y_se_muestra_en_el_detalle()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        static object Venta(double descuento) => new
        {
            tipoDocumento = "01",
            serie = "F001",
            cliente = new { tipoDocumento = "6", numeroDocumento = RucCliente, nombre = "Cliente Uno S.A.C." },
            items = new[] { new { descripcion = "Pollo a la brasa", cantidad = 2, precioUnitario = 59.00, descuentoMonto = descuento } },
            enviarAhora = false
        };

        var emitido = await EmitirAsync(Venta(18.00));
        var invalido = await EmitirAsync(Venta(118.00), HttpStatusCode.BadRequest);
        var item = emitido.GetProperty("items")[0];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(emitido.GetProperty("total").GetDecimal(), Is.EqualTo(100.00m));
            Assert.That(item.GetProperty("precioLista").GetDecimal(), Is.EqualTo(59.00m));
            Assert.That(item.GetProperty("descuentoConIgv").GetDecimal(), Is.EqualTo(18.00m));
            Assert.That(invalido.ToString(), Does.Contain("items[0].descuentoMonto"));
        }
    }

    /// <summary>El logo se guarda solo si es PNG o JPG, se puede consultar y quitar.</summary>
    [Test]
    public async Task Logo_de_la_empresa_se_valida_guarda_y_quita()
    {
        // PNG de 1 × 1 píxel.
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
        var invalido = await _cliente.PutAsJsonAsync("/api/empresas/actual/logo", new { contenidoBase64 = Convert.ToBase64String("no es imagen"u8.ToArray()) });
        var guardado = await _cliente.PutAsJsonAsync("/api/empresas/actual/logo", new { contenidoBase64 = Png });
        var consultado = await Json(await _cliente.GetAsync("/api/empresas/actual/logo"));
        var quitado = await _cliente.DeleteAsync("/api/empresas/actual/logo");
        var sinLogo = await Json(await _cliente.GetAsync("/api/empresas/actual/logo"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalido.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(guardado.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(consultado.GetProperty("tipoContenido").GetString(), Is.EqualTo("image/png"));
            Assert.That(quitado.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(sinLogo.GetProperty("contenidoBase64").ValueKind, Is.EqualTo(JsonValueKind.Null));
        }
    }

    /// <summary>La validación JSON devuelve la ruta y el código del campo anidado inválido.</summary>
    [Test]
    public async Task Validacion_json_identifica_cantidad_anidada()
    {
        var respuesta = await _cliente.PostAsJsonAsync("/api/comprobantes", new
        {
            tipoDocumento = "01",
            serie = "F001",
            items = new[] { new { descripcion = "Producto", cantidad = "invalida", precioUnitario = 10 } }
        });
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var errores = cuerpo.GetProperty("metadata");
        var codigos = cuerpo.GetProperty("messageCodes");
        var campo = errores.EnumerateObject().Single(e => e.Name.Contains("cantidad", StringComparison.OrdinalIgnoreCase)).Name;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(campo, Is.EqualTo("$.items[0].cantidad").IgnoreCase);
            Assert.That(errores.GetProperty(campo)[0].GetString(), Is.Not.Empty);
            Assert.That(codigos.GetProperty(campo)[0].GetString(), Is.EqualTo(InvoiceSystemPE.Common.AppResponseCodes.Messages.Error.InvalidFieldValue));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Las_series_se_crean_y_validan()
    {
        var sinSerie = await EmitirAsync(Factura(), HttpStatusCode.BadRequest);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Errores(sinSerie).GetProperty("serie")[0].GetString(), Does.Contain("Créala en Configuración > Series"));
            Assert.That(sinSerie.GetProperty("messageCodes").GetProperty("serie")[0].GetString(), Is.EqualTo("Dynamic.SeriesNotConfigured"));
        }

        var mala = await _cliente.PostAsJsonAsync("/api/series", new
        {
            tipoDocumento = "01",
            codigo = "B001"
        });
        var malaJson = await Json(mala);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Errores(malaJson).GetProperty("codigo")[0].GetString(), Does.Contain("empieza con F"));
            Assert.That(malaJson.GetProperty("messageCodes").GetProperty("codigo")[0].GetString(), Is.EqualTo("SeriesLabels.Message009"));

            Assert.That((await _cliente.PostAsJsonAsync("/api/series", new
            {
                tipoDocumento = "01",
                codigo = "f001"
            })).StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That((await _cliente.PostAsJsonAsync("/api/series", new
            {
                tipoDocumento = "01",
                codigo = "F001"
            })).StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            var boleta = await Json(await _cliente.PostAsJsonAsync("/api/series", new
            {
                tipoDocumento = "03",
                codigo = "B001",
                ultimoNumero = 120
            }));
            Assert.That(boleta.GetProperty("siguienteNumero").GetInt32(), Is.EqualTo(121), "Continúa la numeración de otro sistema.");
        }

        var series = await Json(await _cliente.GetAsync("/api/series"));
        Assert.That(series.EnumerateArray().Select(s => s.GetProperty("codigo").GetString()), Is.EqualTo(SeriesCreadas));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(Las_series_se_crean_y_validan), AllowFailure = true)]
    public async Task La_factura_se_numera_firma_envia_y_descarga()
    {
        await CrearSerieSiFaltaAsync("01", "F001");

        var primera = await EmitirAsync(Factura());
        var segunda = await EmitirAsync(Factura());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera.GetProperty("serieNumero").GetString(), Is.EqualTo("F001-00000001"));
            Assert.That(segunda.GetProperty("serieNumero").GetString(), Is.EqualTo("F001-00000002"), "Sin saltos ni duplicados.");
            Assert.That(primera.GetProperty("estado").GetString(), Is.EqualTo("Aceptado"));
            Assert.That(primera.GetProperty("total").GetDecimal(), Is.EqualTo(118.00m));
            Assert.That(primera.GetProperty("totalIgv").GetDecimal(), Is.EqualTo(18.00m));
            Assert.That(primera.GetProperty("montoEnLetras").GetString(), Is.EqualTo("CIENTO DIECIOCHO CON 00/100 SOLES"));
            Assert.That(primera.GetProperty("hash").GetString(), Is.Not.Empty);
            Assert.That(primera.GetProperty("sunatMensaje").GetString(), Does.StartWith("SUNAT aceptó el comprobante."));
            Assert.That(primera.GetProperty("tieneCdr").GetBoolean(), Is.True);
            Assert.That(primera.TryGetProperty("id", out _), Is.False, "La API no muestra el Id interno.");
        }

        var id = primera.GetProperty("idPublico").GetGuid();
        var xml = await _cliente.GetAsync($"/api/comprobantes/{id}/xml");
        var cdr = await _cliente.GetAsync($"/api/comprobantes/{id}/cdr");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(xml.Content.Headers.ContentDisposition?.FileName, Is.EqualTo("20131312955-01-F001-1.xml"));
            Assert.That(FirmadorXml.EsFirmaValida(await xml.Content.ReadAsByteArrayAsync(), _sunat.UltimoCertificado), Is.True);
            Assert.That(FirmadorXml.LeerHash(await xml.Content.ReadAsByteArrayAsync()), Is.EqualTo(primera.GetProperty("hash").GetString()));
            Assert.That(cdr.Content.Headers.ContentDisposition?.FileName, Is.EqualTo("R-20131312955-01-F001-1.zip"));
        }

        var detalle = await Json(await _cliente.GetAsync($"/api/comprobantes/{id}"));
        Assert.That(detalle.GetProperty("items")[0].GetProperty("descripcion").GetString(), Is.EqualTo("Pollo a la brasa"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(La_factura_se_numera_firma_envia_y_descarga), AllowFailure = true)]
    public async Task La_boleta_puede_ir_sin_cliente_hasta_el_monto_de_la_norma()
    {
        await CrearSerieSiFaltaAsync("03", "B001");

        var boleta = await EmitirAsync(new
        {
            tipoDocumento = "03",
            serie = "B001",
            items = new[] { new { descripcion = "Gaseosa", cantidad = 2, precioUnitario = 5.50 } }
        });
        var grande = await EmitirAsync(new
        {
            tipoDocumento = "03",
            serie = "B001",
            items = new[] { new { descripcion = "Banquete", cantidad = 1, precioUnitario = 800 } }
        }, HttpStatusCode.BadRequest);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(boleta.GetProperty("clienteTipoDocumento").GetString(), Is.EqualTo("0"));
            Assert.That(boleta.GetProperty("clienteNombre").GetString(), Is.EqualTo(ComprobantesService.ClienteVarios));
            Assert.That(boleta.GetProperty("estado").GetString(), Is.EqualTo("Aceptado"));
            Assert.That(Errores(grande).GetProperty("cliente.tipoDocumento")[0].GetString(), Does.Contain("debe identificar al cliente"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(La_boleta_puede_ir_sin_cliente_hasta_el_monto_de_la_norma), AllowFailure = true)]
    public async Task Los_errores_de_datos_no_gastan_numero()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        var antes = await SiguienteNumeroAsync("01", "F001");

        var conDni = await EmitirAsync(new
        {
            tipoDocumento = "01",
            serie = "F001",
            cliente = new
            {
                tipoDocumento = "1",
                numeroDocumento = "45678901",
                nombre = "Ana Quispe"
            },
            items = new[] { new { descripcion = "", cantidad = 0, precioUnitario = 10 } }
        }, HttpStatusCode.BadRequest);

        var errores = Errores(conDni);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(errores.TryGetProperty("items[0].descripcion", out _), Is.True);
            Assert.That(errores.TryGetProperty("items[0].cantidad", out _), Is.True);
            Assert.That(await SiguienteNumeroAsync("01", "F001"), Is.EqualTo(antes));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(Los_errores_de_datos_no_gastan_numero), AllowFailure = true)]
    public async Task La_misma_clave_de_idempotencia_devuelve_el_mismo_comprobante()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        var antes = await SiguienteNumeroAsync("01", "F001");

        var primera = await EmitirAsync(Factura("pedido-123"));
        var repetida = await EmitirAsync(Factura("pedido-123"));
        var diferente = await _cliente.PostAsJsonAsync("/api/comprobantes", Factura("pedido-123", false));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(repetida.GetProperty("idPublico").GetGuid(), Is.EqualTo(primera.GetProperty("idPublico").GetGuid()));
            Assert.That(diferente.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(await SiguienteNumeroAsync("01", "F001"), Is.EqualTo(antes + 1));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(La_misma_clave_de_idempotencia_devuelve_el_mismo_comprobante), AllowFailure = true)]
    public async Task Si_SUNAT_no_responde_queda_para_reintentar_y_se_puede_reenviar()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        _sunat.Responder = _ => new RespuestaSunat(ResultadoEnvio.ErrorTemporal, null, "No se pudo comunicar con SUNAT. Lo volveremos a enviar automáticamente.", "timeout", [], null, 60000);

        var pendiente = await EmitirAsync(Factura());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pendiente.GetProperty("estado").GetString(), Is.EqualTo("ErrorEnvio"));
            Assert.That(pendiente.GetProperty("proximoIntento").ValueKind, Is.EqualTo(JsonValueKind.String));
            Assert.That(pendiente.GetProperty("intentosEnvio").GetInt32(), Is.EqualTo(1));
        }

        _sunat.Responder = SunatFalso.Aceptado;
        var id = pendiente.GetProperty("idPublico").GetGuid();
        var reenviado = await Json(await _cliente.PostAsync($"/api/comprobantes/{id}/reenviar", null));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(reenviado.GetProperty("estado").GetString(), Is.EqualTo("Aceptado"));
            Assert.That(reenviado.GetProperty("intentosEnvio").GetInt32(), Is.EqualTo(2));
            Assert.That(reenviado.GetProperty("proximoIntento").ValueKind, Is.EqualTo(JsonValueKind.Null));
        }

        var otraVez = await _cliente.PostAsync($"/api/comprobantes/{id}/reenviar", null);
        Assert.That(otraVez.StatusCode, Is.EqualTo(HttpStatusCode.Conflict), "Un comprobante aceptado no se reenvía.");
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(Si_SUNAT_no_responde_queda_para_reintentar_y_se_puede_reenviar), AllowFailure = true)]
    public async Task Un_rechazo_de_SUNAT_queda_registrado_con_su_mensaje()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        _sunat.Responder = _ => new RespuestaSunat(ResultadoEnvio.Rechazado, "3244", "SUNAT: Debe consignar la informacion del tipo de transaccion del comprobante (código 3244).", null, [], null, 300);

        var rechazado = await EmitirAsync(Factura());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rechazado.GetProperty("estado").GetString(), Is.EqualTo("Rechazado"));
            Assert.That(rechazado.GetProperty("sunatCodigo").GetString(), Is.EqualTo("3244"));
            Assert.That(rechazado.GetProperty("sunatMensaje").GetString(), Is.EqualTo("SUNAT: Debe consignar la informacion del tipo de transaccion del comprobante (código 3244)."));
        }
        var reenvio = await _cliente.PostAsync($"/api/comprobantes/{rechazado.GetProperty("idPublico").GetGuid()}/reenviar", null);
        var conflicto = await Json(reenvio);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(conflicto.GetProperty("message").GetString(), Does.Contain("Emite uno nuevo"));
            Assert.That(conflicto.GetProperty("messageCode").GetString(), Is.EqualTo("DocumentMessages.Message003"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(Un_rechazo_de_SUNAT_queda_registrado_con_su_mensaje), AllowFailure = true)]
    public async Task El_Worker_envia_los_pendientes_de_todas_las_empresas()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        var pendiente = await EmitirAsync(Factura(enviarAhora: false));
        Assert.That(pendiente.GetProperty("estado").GetString(), Is.EqualTo("PendienteEnvio"));
        var id = pendiente.GetProperty("idPublico").GetGuid();

        // Lo mismo que hace SunatDispatchJob: un alcance sin filtro de empresa por comprobante.
        List<Guid> porEnviar;
        using (var scope = _factory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<IControlEmpresaActual>().QuitarFiltro();
            porEnviar = await scope.ServiceProvider.GetRequiredService<IRepositorioComprobantes>().ListarPorEnviarAsync(DateTime.UtcNow, 20);
        }

        Assert.That(porEnviar, Does.Contain(id));
        using (var scope = _factory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<IControlEmpresaActual>().QuitarFiltro();
            var respuesta = await scope.ServiceProvider.GetRequiredService<IEnvioComprobantes>().EnviarAsync(id);
            Assert.That(respuesta?.Resultado, Is.EqualTo(ResultadoEnvio.Aceptado));
        }

        var detalle = await Json(await _cliente.GetAsync($"/api/comprobantes/{id}"));
        Assert.That(detalle.GetProperty("estado").GetString(), Is.EqualTo("Aceptado"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(El_Worker_envia_los_pendientes_de_todas_las_empresas), AllowFailure = true)]
    public async Task La_lista_filtra_y_busca_por_serie_y_numero()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        await EmitirAsync(Factura());

        var todos = await Json(await _cliente.GetAsync("/api/comprobantes"));
        var porNumero = await Json(await _cliente.GetAsync("/api/comprobantes?buscar=f001-00000002"));
        var rechazados = await Json(await _cliente.GetAsync("/api/comprobantes?estado=Rechazado"));
        var boletas = await Json(await _cliente.GetAsync("/api/comprobantes?tipoDocumento=03"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(todos.GetProperty("total").GetInt32(), Is.GreaterThanOrEqualTo(5));
            Assert.That(porNumero.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("serieNumero").GetString()), Is.EqualTo(ResultadoBusqueda));
            Assert.That(rechazados.GetProperty("items").EnumerateArray().All(c => c.GetProperty("estado").GetString() == "Rechazado"), Is.True);
            Assert.That(boletas.GetProperty("items").EnumerateArray().All(c => c.GetProperty("tipoDocumento").GetString() == "03"), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="tipo">Valor de entrada 'tipo'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<int> SiguienteNumeroAsync(string tipo, string codigo)
    {
        var series = await Json(await _cliente.GetAsync($"/api/series?tipoDocumento={tipo}"));

        return series.EnumerateArray().Single(s => s.GetProperty("codigo").GetString() == codigo).GetProperty("siguienteNumero").GetInt32();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(La_lista_filtra_y_busca_por_serie_y_numero), AllowFailure = true)]
    public async Task El_cliente_escrito_al_emitir_queda_registrado_y_se_completa_la_proxima_vez()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        var antes = await _cliente.GetAsync("/api/clientes/consultar?tipoDocumento=6&numero=20100066603");
        Assert.That(antes.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "No está registrado ni en el padrón simulado.");

        await EmitirAsync(new
        {
            tipoDocumento = "01",
            serie = "F001",
            cliente = new
            {
                tipoDocumento = "6",
                numeroDocumento = "20100066603",
                nombre = "Comercial Nueva S.A.C.",
                direccion = "Jr. Lampa 456"
            },
            items = new[] { new { descripcion = "Servicio", cantidad = 1, precioUnitario = 100 } }
        });

        var despues = await Json(await _cliente.GetAsync("/api/clientes/consultar?tipoDocumento=6&numero=20100066603"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(despues.GetProperty("origen").GetString(), Is.EqualTo("Cliente"));
            Assert.That(despues.GetProperty("nombre").GetString(), Is.EqualTo("Comercial Nueva S.A.C."));
            Assert.That(despues.GetProperty("direccion").GetString(), Is.EqualTo("Jr. Lampa 456"));
            Assert.That(despues.GetProperty("idPublico").ValueKind, Is.EqualTo(JsonValueKind.String));
        }

        // Otra venta al mismo RUC no crea un cliente repetido.
        await EmitirAsync(new
        {
            tipoDocumento = "01",
            serie = "F001",
            cliente = new
            {
                tipoDocumento = "6",
                numeroDocumento = "20100066603",
                nombre = "Comercial Nueva S.A.C."
            },
            items = new[] { new { descripcion = "Servicio", cantidad = 1, precioUnitario = 50 } }
        });
        var clientes = await Json(await _cliente.GetAsync("/api/clientes?buscar=20100066603"));
        Assert.That(clientes.GetProperty("total").GetInt32(), Is.EqualTo(1));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(El_cliente_escrito_al_emitir_queda_registrado_y_se_completa_la_proxima_vez), AllowFailure = true)]
    public async Task Si_no_es_cliente_busca_en_SUNAT_o_RENIEC_y_avisa_si_el_RUC_tiene_problemas()
    {
        var ruc = await Json(await _cliente.GetAsync("/api/clientes/consultar?tipoDocumento=6&numero=20600012348"));
        var dni = await Json(await _cliente.GetAsync("/api/clientes/consultar?tipoDocumento=1&numero=45678912"));
        var malo = await _cliente.GetAsync("/api/clientes/consultar?tipoDocumento=6&numero=20600012349");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ruc.GetProperty("origen").GetString(), Is.EqualTo("Sunat"));
            Assert.That(ruc.GetProperty("nombre").GetString(), Is.EqualTo("DISTRIBUIDORA ANDINA S.A.C."));
            Assert.That(ruc.GetProperty("aviso").GetString(), Does.Contain("BAJA DE OFICIO"));
            Assert.That(ruc.GetProperty("idPublico").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(dni.GetProperty("origen").GetString(), Is.EqualTo("Reniec"));
            Assert.That(dni.GetProperty("nombre").GetString(), Is.EqualTo("ANA QUISPE ROJAS"));
            Assert.That(malo.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(Errores(await Json(malo)).GetProperty("numeroDocumento")[0].GetString(), Does.Contain("no es válido"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(Si_no_es_cliente_busca_en_SUNAT_o_RENIEC_y_avisa_si_el_RUC_tiene_problemas), AllowFailure = true)]
    public async Task La_fecha_de_emision_puede_ser_de_hasta_tres_dias_atras_pero_no_futura()
    {
        await CrearSerieSiFaltaAsync("03", "B001");
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        /// <summary>
        /// Crea el cuerpo de una boleta de prueba con la fecha indicada.
        /// </summary>
        /// <param name="fecha">Fecha de emisión que se enviará en la boleta.</param>
        /// <returns>El cuerpo anónimo para la solicitud de emisión.</returns>
        static object Boleta(DateOnly fecha)
        {
            return new
            {
                tipoDocumento = "03",
                serie = "B001",
                fechaEmision = fecha.ToString("yyyy-MM-dd"),
                items = new[] { new { descripcion = "Gaseosa", cantidad = 1, precioUnitario = 5 } }
            }
            ;
        }
        var anterior = await EmitirAsync(Boleta(hoy.AddDays(-2)));
        var muyAntigua = await EmitirAsync(Boleta(hoy.AddDays(-4)), HttpStatusCode.BadRequest);
        var futura = await EmitirAsync(Boleta(hoy.AddDays(1)), HttpStatusCode.BadRequest);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(anterior.GetProperty("fechaEmision").GetString(), Does.StartWith(hoy.AddDays(-2).ToString("yyyy-MM-dd")));
            Assert.That(Errores(muyAntigua).GetProperty("fechaEmision")[0].GetString(), Does.Contain("3 días"));
            Assert.That(muyAntigua.GetProperty("messageCodes").GetProperty("fechaEmision")[0].GetString(), Is.EqualTo("ValidationDetails.EmissionDateLimit"));
            Assert.That(Errores(futura).GetProperty("fechaEmision")[0].GetString(), Does.Contain("posterior a hoy"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [DependsOnTest(nameof(La_fecha_de_emision_puede_ser_de_hasta_tres_dias_atras_pero_no_futura), AllowFailure = true)]
    public async Task La_factura_al_credito_lleva_sus_cuotas()
    {
        await CrearSerieSiFaltaAsync("01", "F001");
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        /// <summary>
        /// Crea el cuerpo de una factura al crédito con las cuotas especificadas.
        /// </summary>
        /// <param name="cuotas">Cuotas de pago que se incluirán en la factura.</param>
        /// <returns>El cuerpo anónimo para la solicitud de emisión.</returns>
        static object Credito(params (decimal Monto, DateOnly Vence)[] cuotas)
        {
            return new
            {
                tipoDocumento = "01",
                serie = "F001",
                cliente = new
                {
                    tipoDocumento = "6",
                    numeroDocumento = RucCliente,
                    nombre = "Cliente Uno S.A.C."
                },
                items = new[] { new { descripcion = "Pollo a la brasa", cantidad = 2, precioUnitario = 59.00 } },
                formaPago = "Credito",
                cuotas = cuotas.Select(c => new { monto = c.Monto, fechaVencimiento = c.Vence.ToString("yyyy-MM-dd") }).ToArray()
            }
            ;
        }
        var factura = await EmitirAsync(Credito((60m, hoy.AddDays(30)), (58m, hoy.AddDays(60))));
        var sinCuotas = await EmitirAsync(Credito(), HttpStatusCode.BadRequest);
        var vencida = await EmitirAsync(Credito((118m, hoy)), HttpStatusCode.BadRequest);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(factura.GetProperty("formaPago").GetString(), Is.EqualTo("Credito"));
            Assert.That(factura.GetProperty("cuotas").GetArrayLength(), Is.EqualTo(2));
            Assert.That(Errores(sinCuotas).GetProperty("cuotas")[0].GetString(), Does.Contain("al menos una cuota"));
            Assert.That(Errores(vencida).GetProperty("cuotas")[0].GetString(), Does.Contain("posterior a la fecha de emisión"));
        }
    }
}