using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Pagos;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>Comprueba el contrato HTTP de Culqi sin efectuar pagos ni conexiones externas.</summary>
[TestFixture]
public sealed class ClienteCulqiTests
{
    private sealed class ManejadorFalso : HttpMessageHandler
    {
        public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Responder { get; init; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Responder(request, cancellationToken);
        }
    }

    /// <summary>El registro usa solamente un token temporal y recupera una referencia de prueba enmascarada.</summary>
    [Test]
    public async Task Tarjeta_de_prueba_solo_acepta_token_y_valida_propietario()
    {
        var manejador = new ManejadorFalso
        {
            Responder = async (request, ct) =>
            {
                var cuerpo = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/v2/cards"));
                    Assert.That(cuerpo.GetProperty("customer_id").GetString(), Is.EqualTo("cus_test_123"));
                    Assert.That(cuerpo.GetProperty("token_id").GetString(), Is.EqualTo("tkn_test_123"));
                    Assert.That(cuerpo.TryGetProperty("card_number", out _), Is.False);
                    Assert.That(cuerpo.TryGetProperty("cvv", out _), Is.False);
                }
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "crd_test_123", customer_id = "cus_test_123", token = new { last_four = "1234", iin = new { card_brand = "Visa" } } }) };
            }
        };
        var opciones = Options.Create(new OpcionesCulqi { HabilitarTarjetasPrueba = true, UrlBase = "https://pasarela.example.invalid/", RutaClientes = "v2/customers", RutaTarjetas = "v2/cards", ClavePrivada = "sk_test_ficticia", SegundosEspera = 5 });
        var cliente = new ClienteTarjetasCulqi(new HttpClient(manejador), opciones);
        var tarjeta = await cliente.CrearTarjetaAsync("cus_test_123", "tkn_test_123");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(tarjeta.UltimosCuatro, Is.EqualTo("1234"));
            Assert.That(tarjeta.Marca, Is.EqualTo("Visa"));
            Assert.That(tarjeta.ToString(), Does.Not.Contain("crd_test_123"));
        }
        await Assert.ThrowsAsync<ArgumentException>(async () => await cliente.CrearTarjetaAsync("cus_test_123", "tkn_live_123"));
        opciones.Value.HabilitarTarjetasPrueba = false;
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await cliente.CrearTarjetaAsync("cus_test_123", "tkn_test_123"));
    }

    /// <summary>Una respuesta HTTP 200 que requiere 3DS no confirma el registro de la tarjeta.</summary>
    [Test]
    public async Task Tarjeta_que_requiere_3ds_no_se_considera_creada()
    {
        var manejador = new ManejadorFalso { Responder = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = "crd_test_123", customer_id = "cus_test_123", authentication = "required", source = new { last_four = "1234", iin = new { card_brand = "Visa" } } }) }) };
        var opciones = Options.Create(new OpcionesCulqi { HabilitarTarjetasPrueba = true, UrlBase = "https://pasarela.example.invalid/", RutaClientes = "v2/customers", RutaTarjetas = "v2/cards", ClavePrivada = "sk_test_ficticia", SegundosEspera = 5 });
        var cliente = new ClienteTarjetasCulqi(new HttpClient(manejador), opciones);

        await Assert.ThrowsAsync<HttpRequestException>(async () => await cliente.CrearTarjetaAsync("cus_test_123", "tkn_test_123"));
    }

    /// <summary>La consulta informa el estado y admite el objeto source documentado por Culqi.</summary>
    [Test]
    public async Task Consultar_tarjeta_exige_identidad_y_estado_activo()
    {
        var activa = true;
        var manejador = new ManejadorFalso
        {
            Responder = (request, _) =>
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo("https://pasarela.example.invalid/v2/cards/crd_test_123"));
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = "crd_test_123", customer_id = "cus_test_123", active = activa, source = new { last_four = "1234", iin = new { card_brand = "Visa" } } }) });
        }
        };
        var opciones = Options.Create(new OpcionesCulqi { HabilitarTarjetasPrueba = true, UrlBase = "https://pasarela.example.invalid/", RutaClientes = "v2/customers", RutaTarjetas = "v2/cards", ClavePrivada = "sk_test_ficticia", SegundosEspera = 5 });
        var cliente = new ClienteTarjetasCulqi(new HttpClient(manejador), opciones);
        Assert.That((await cliente.ConsultarTarjetaAsync("crd_test_123")).ClienteId, Is.EqualTo("cus_test_123"));
        activa = false;
        Assert.That((await cliente.ConsultarTarjetaAsync("crd_test_123")).Activa, Is.False);
        await Assert.ThrowsAsync<ArgumentException>(async () => await cliente.ConsultarTarjetaAsync("crd_live_123"));
    }

    /// <summary>La eliminación usa la ruta configurada y solo considera confirmado el HTTP 200 documentado.</summary>
    [Test]
    public async Task Eliminar_tarjeta_valida_entorno_ruta_y_respuesta()
    {
        var estado = HttpStatusCode.OK;
        var llamadas = 0;
        var manejador = new ManejadorFalso
        {
            Responder = (request, _) =>
            {
                llamadas++;
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                    Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo("https://pasarela.example.invalid/v2/cards/crd_test_123"));
                }
                return Task.FromResult(new HttpResponseMessage(estado));
            }
        };
        var opciones = Options.Create(new OpcionesCulqi { HabilitarTarjetasPrueba = true, UrlBase = "https://pasarela.example.invalid/", RutaClientes = "v2/customers", RutaTarjetas = "v2/cards", ClavePrivada = "sk_test_ficticia", SegundosEspera = 5 });
        var cliente = new ClienteTarjetasCulqi(new HttpClient(manejador), opciones);

        await cliente.EliminarTarjetaAsync("crd_test_123");
        estado = HttpStatusCode.NotFound;
        await Assert.ThrowsAsync<HttpRequestException>(async () => await cliente.EliminarTarjetaAsync("crd_test_123"));
        await Assert.ThrowsAsync<ArgumentException>(async () => await cliente.EliminarTarjetaAsync("crd_live_123"));
        await Assert.ThrowsAsync<ArgumentException>(async () => await cliente.EliminarTarjetaAsync("crd_test_123?otro=1"));
        Assert.That(llamadas, Is.EqualTo(2));
    }

    /// <summary>El cliente de prueba usa la ruta configurada y no acepta identificadores productivos.</summary>
    [Test]
    public async Task Cliente_de_pasarela_se_crea_solo_en_prueba()
    {
        var manejador = new ManejadorFalso
        {
            Responder = async (request, ct) =>
            {
                Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/v2/customers"));
                var cuerpo = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                Assert.That(cuerpo.GetProperty("email").GetString(), Is.EqualTo("ana@example.invalid"));
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "cus_test_123" }) };
            }
        };
        var opciones = Options.Create(new OpcionesCulqi { HabilitarTarjetasPrueba = true, UrlBase = "https://pasarela.example.invalid/", RutaClientes = "v2/customers", RutaTarjetas = "v2/cards", ClavePrivada = "sk_test_ficticia", SegundosEspera = 5 });
        var cliente = new ClienteTarjetasCulqi(new HttpClient(manejador), opciones);
        Assert.That(await cliente.CrearClienteAsync(new DatosClientePasarela("Ana", "Pérez", "ana@example.invalid", "Dirección", "Lima", "PE", "999999999")), Is.EqualTo("cus_test_123"));
        opciones.Value.UrlBase = "http://pasarela.example.invalid/";
        Assert.That(cliente.Disponible(), Is.False);
    }

    /// <summary>La creación usa Bearer de prueba, centavos y confirma la orden para permitir el pago.</summary>
    [Test]
    public async Task Crear_orden_envia_contrato_sin_confirmarla()
    {
        var secreto = "sk_test_credencial-ficticia";
        var manejador = new ManejadorFalso
        {
            Responder = async (request, ct) =>
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                    Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo("https://pasarela.example.invalid/v2/orders"));
                    Assert.That(request.Headers.Authorization.Parameter, Is.EqualTo(secreto));
                }
                var cuerpo = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(cuerpo.GetProperty("amount").GetInt64(), Is.EqualTo(3900));
                    Assert.That(cuerpo.GetProperty("confirm").GetBoolean(), Is.True);
                    Assert.That(cuerpo.TryGetProperty("card_number", out _), Is.False);
                }

                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "ord_test_123", amount = 3900, currency_code = "PEN", order_number = "solicitud-123", state = "pending" }) };
            }
        };
        var cliente = CrearCliente(manejador, secreto);
        var datos = new DatosOrdenCulqi(3900, "PEN", "Plan básico", "solicitud-123", new PagadorCulqi("Ana", "Pérez", "ana@example.invalid", "+51999999999"), DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(), true);

        var orden = await cliente.CrearOrdenAsync(datos);

        Assert.That(orden.Id, Is.EqualTo("ord_test_123"));
    }

    /// <summary>El flujo de pasarela usa la descripción configurada y confirma la orden al crearla.</summary>
    [Test]
    public async Task Preparacion_de_pasarela_envia_descripcion_configurada_y_confirmacion()
    {
        var id = Guid.NewGuid();
        var manejador = new ManejadorFalso
        {
            Responder = async (request, ct) =>
            {
                var cuerpo = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(cuerpo.GetProperty("description").GetString(), Is.EqualTo("Plan de prueba"));
                    Assert.That(cuerpo.GetProperty("confirm").GetBoolean(), Is.True);
                }
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "ord_test_123", amount = 3900, currency_code = "PEN", order_number = id.ToString("N"), state = "pending" }) };
            }
        };
        var opciones = Options.Create(new OpcionesCulqi { UrlBase = "https://pasarela.example.invalid/", RutaOrdenes = "v2/orders", ClavePrivada = "sk_test_ficticia", DescripcionOrden = "Plan de prueba", SegundosEspera = 5 });
        var cliente = new ClienteCulqi(new HttpClient(manejador), opciones);

        var orden = await cliente.CrearAsync(new SolicitudOrdenPasarela(id, 39m, "Ana", "Pérez", "ana@example.invalid", "+51999999999", DateTime.UtcNow.AddHours(1)));

        Assert.That(orden.Estado, Is.EqualTo("pending"));
    }

    /// <summary>Un cargo tokenizado usa credenciales de prueba y no envía datos de tarjeta.</summary>
    [Test]
    public async Task Crear_cargo_envia_token_temporal_y_metadata_sin_numero_de_tarjeta()
    {
        var ordenId = Guid.NewGuid();
        var manejador = new ManejadorFalso
        {
            Responder = async (request, ct) =>
            {
                Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo("https://pasarela.example.invalid/v2/charges"));
                var cuerpo = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(cuerpo.GetProperty("source_id").GetString(), Is.EqualTo("tkn_test_ficticio"));
                    Assert.That(cuerpo.GetProperty("metadata").GetProperty("order_id").GetString(), Is.EqualTo(ordenId.ToString("N")));
                    Assert.That(cuerpo.TryGetProperty("card_number", out _), Is.False);
                    Assert.That(cuerpo.TryGetProperty("cvv", out _), Is.False);
                }
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "chr_test_123", amount = 3900, current_amount = 3900, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = ordenId.ToString("N") } }) };
            }
        };
        var opciones = Options.Create(new OpcionesCulqi { Habilitado = true, HabilitarCargosPrueba = true, UrlBase = "https://pasarela.example.invalid/", RutaOrdenes = "v2/orders", RutaCargos = "v2/charges", ClavePrivada = "sk_test_ficticia", ClavePublica = "pk_test_ficticia", DescripcionOrden = "Plan de prueba", SegundosEspera = 5 });
        IPasarelaCargos cliente = new ClienteCulqi(new HttpClient(manejador), opciones);
        var solicitud = new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio");

        var cargo = await cliente.CrearAsync(solicitud);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cargo.OrdenId, Is.EqualTo(ordenId));
            Assert.That(cargo.Capturado, Is.True);
            Assert.That(solicitud.ToString(), Does.Not.Contain("tkn_test_ficticio"));
        }
    }

    /// <summary>El cargo recurrente exige habilitación expresa y usa únicamente la referencia de prueba.</summary>
    [Test]
    public async Task Cargo_recurrente_usa_tarjeta_de_prueba_y_metadato_de_orden()
    {
        var orden = Guid.NewGuid();
        var llamadas = 0;
        var manejador = new ManejadorFalso
        {
            Responder = async (request, ct) =>
        {
            llamadas++;
            var cuerpo = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cuerpo.GetProperty("source_id").GetString(), Is.EqualTo("crd_test_ficticia"));
                Assert.That(cuerpo.GetProperty("amount").GetInt32(), Is.EqualTo(3900));
                Assert.That(cuerpo.GetProperty("metadata").GetProperty("order_id").GetString(), Is.EqualTo(orden.ToString("N")));
                Assert.That(cuerpo.TryGetProperty("cvv", out _), Is.False);
            }
            return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "chr_test_123", amount = 3900, current_amount = 3900, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = orden.ToString("N") } }) };
        }
        };
        var opciones = Options.Create(new OpcionesCulqi { Habilitado = true, HabilitarCargosPrueba = true, UrlBase = "https://pasarela.example.invalid/", RutaOrdenes = "v2/orders", RutaCargos = "v2/charges", ClavePrivada = "sk_test_ficticia", ClavePublica = "pk_test_ficticia", DescripcionOrden = "Plan de prueba", SegundosEspera = 5 });
        IPasarelaCargosRecurrentes cliente = new ClienteCulqi(new HttpClient(manejador), opciones);
        var datos = new SolicitudCargoRecurrentePasarela(orden, 39, "ana@example.invalid", "crd_test_ficticia");

        Assert.That(cliente.Disponible(), Is.False);
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await cliente.CrearAsync(datos));
        opciones.Value.HabilitarCargosRecurrentesPrueba = true;
        var resultado = await cliente.CrearAsync(datos);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.OrdenId, Is.EqualTo(orden));
            Assert.That(datos.ToString(), Does.Not.Contain("crd_test_ficticia"));
        }
        await Assert.ThrowsAsync<ArgumentException>(async () => await cliente.CrearAsync(new SolicitudCargoRecurrentePasarela(orden, 39, "ana@example.invalid", "crd_live_ficticia")));
        Assert.That(llamadas, Is.EqualTo(1));
    }

    /// <summary>Una respuesta que requiere 3DS no se interpreta como pago confirmado con ninguno de los códigos documentados.</summary>
    [TestCase(HttpStatusCode.OK)]
    [TestCase(HttpStatusCode.Created)]
    public async Task Cargo_que_requiere_3ds_no_se_considera_aprobado(HttpStatusCode codigo)
    {
        var manejador = new ManejadorFalso { Responder = (_, _) => Task.FromResult(new HttpResponseMessage(codigo) { Content = JsonContent.Create(new { authentication = "required" }) }) };
        var opciones = Options.Create(new OpcionesCulqi { Habilitado = true, HabilitarCargosPrueba = true, UrlBase = "https://pasarela.example.invalid/", RutaOrdenes = "v2/orders", RutaCargos = "v2/charges", ClavePrivada = "sk_test_ficticia", ClavePublica = "pk_test_ficticia", DescripcionOrden = "Plan de prueba", SegundosEspera = 5 });
        IPasarelaCargos cliente = new ClienteCulqi(new HttpClient(manejador), opciones);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await cliente.CrearAsync(new SolicitudCargoPasarela(Guid.NewGuid(), 39m, "ana@example.invalid", "tkn_test_ficticio")));
    }

    /// <summary>
    /// Como la documentación se contradice entre 200 y 201, un cargo creado se reconoce por su contenido (objeto cargo
    /// completo de la misma orden) con cualquiera de los dos códigos; el pago se confirma después consultándolo.
    /// </summary>
    [TestCase(HttpStatusCode.OK)]
    [TestCase(HttpStatusCode.Created)]
    public async Task Cargo_completo_se_reconoce_por_su_contenido_con_200_o_201(HttpStatusCode codigo)
    {
        var ordenId = Guid.NewGuid();
        var manejador = new ManejadorFalso { Responder = (_, _) => Task.FromResult(new HttpResponseMessage(codigo) { Content = JsonContent.Create(new { id = "chr_test_123", amount = 3900, current_amount = 3900, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = ordenId.ToString("N") } }) }) };
        IPasarelaCargos cliente = new ClienteCulqi(new HttpClient(manejador), OpcionesCargos());

        var cargo = await cliente.CrearAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio"));

        Assert.That(cargo.Id, Is.EqualTo("chr_test_123"));
    }

    /// <summary>Un cargo de otra orden o importe no se acepta aunque la respuesta tenga formato válido.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task Cargo_creado_debe_coincidir_con_orden_e_importe(bool cambiaOrden)
    {
        var ordenId = Guid.NewGuid();
        var ordenRecibida = cambiaOrden ? Guid.NewGuid() : ordenId;
        var importeRecibido = cambiaOrden ? 3900 : 4000;
        var manejador = new ManejadorFalso { Responder = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "chr_test_123", amount = importeRecibido, current_amount = importeRecibido, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = ordenRecibida.ToString("N") } }) }) };
        IPasarelaCargos cliente = new ClienteCulqi(new HttpClient(manejador), OpcionesCargos());

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await cliente.CrearAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio")));
    }
    /// <summary>El identificador de dispositivo de Culqi3DS viaja en antifraud_details y solo cuando se envía; uno inválido no llega al proveedor.</summary>
    [Test]
    public async Task Dispositivo_3ds_se_envia_en_antifraud_details()
    {
        var ordenId = Guid.NewGuid();
        var cuerpos = new List<string>();
        var manejador = new ManejadorFalso
        {
            Responder = async (solicitud, cancellationToken) =>
            {
                cuerpos.Add(await solicitud.Content.ReadAsStringAsync(cancellationToken));
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "chr_test_123", amount = 3900, current_amount = 3900, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = ordenId.ToString("N") } }) };
            }
        };
        IPasarelaCargos cliente = new ClienteCulqi(new HttpClient(manejador), OpcionesCargos());

        await cliente.CrearAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio", "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c"));
        await cliente.CrearAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio"));
        await Assert.ThrowsAsync<ArgumentException>(async () => await cliente.CrearAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio", "<script>")));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cuerpos, Has.Count.EqualTo(2));
            Assert.That(cuerpos[0], Does.Contain("\"antifraud_details\":{\"device_finger_print_id\":\"3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c\"}"));
            Assert.That(cuerpos[1], Does.Not.Contain("antifraud_details"));
        }
    }

    /// <summary>
    /// Un desafío 3DS solo se reconoce con el contrato configurado (código, indicador y valor exactos), sin objeto cargo y
    /// cuando el primer cargo llevó dispositivo; sin contrato la misma respuesta es incierta.
    /// </summary>
    [Test]
    public async Task Desafio_3ds_solo_se_reconoce_con_el_contrato_configurado()
    {
        var ordenId = Guid.NewGuid();
        var cuerpo = new { action_code = "REVIEW" };
        var manejador = new ManejadorFalso { Responder = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(cuerpo) }) };
        IPasarelaCargos conContrato = new ClienteCulqi(new HttpClient(manejador), OpcionesCargos(new OpcionesAutenticacion3DSCulqi { Habilitada = true, CodigoHttpDesafio = 200, CampoIndicador = "action_code", ValorIndicador = "REVIEW" }));
        IPasarelaCargos otroValor = new ClienteCulqi(new HttpClient(manejador), OpcionesCargos(new OpcionesAutenticacion3DSCulqi { Habilitada = true, CodigoHttpDesafio = 200, CampoIndicador = "action_code", ValorIndicador = "OTRO" }));
        IPasarelaCargos otroCodigo = new ClienteCulqi(new HttpClient(manejador), OpcionesCargos(new OpcionesAutenticacion3DSCulqi { Habilitada = true, CodigoHttpDesafio = 201, CampoIndicador = "action_code", ValorIndicador = "REVIEW" }));
        IPasarelaCargos sinContrato = new ClienteCulqi(new HttpClient(manejador), OpcionesCargos());
        const string dispositivo = "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(conContrato.AutenticacionDisponible(), Is.True);
            Assert.That(sinContrato.AutenticacionDisponible(), Is.False);
            await Assert.ThrowsAsync<DesafioAutenticacionException>(async () => await conContrato.CrearAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio", dispositivo)));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await conContrato.CrearAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio")));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await otroValor.CrearAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio", dispositivo)));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await otroCodigo.CrearAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio", dispositivo)));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await sinContrato.CrearAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio", dispositivo)));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await sinContrato.ContinuarAsync(new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio", dispositivo), new DatosAutenticacion3DS("05", "x", "c", "2.2.0", "d")));
        }
    }

    /// <summary>
    /// La continuación envía authentication_3DS con los nombres documentados, el mismo token y dispositivo; un nuevo
    /// desafío o un cuerpo sin cargo en la continuación es incierto, y un cargo completo de la misma orden se acepta.
    /// </summary>
    [Test]
    public async Task Continuacion_3ds_envia_autenticacion_y_no_acepta_otro_desafio()
    {
        var ordenId = Guid.NewGuid();
        var cuerpos = new List<string>();
        var desafio = true;
        var manejador = new ManejadorFalso
        {
            Responder = async (solicitud, cancellationToken) =>
            {
                cuerpos.Add(await solicitud.Content.ReadAsStringAsync(cancellationToken));
                return desafio
                    ? new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { action_code = "REVIEW" }) }
                    : new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "chr_test_3ds", amount = 3900, current_amount = 3900, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = ordenId.ToString("N") } }) };
            }
        };
        IPasarelaCargos cliente = new ClienteCulqi(new HttpClient(manejador), OpcionesCargos(new OpcionesAutenticacion3DSCulqi { Habilitada = true, CodigoHttpDesafio = 200, CampoIndicador = "action_code", ValorIndicador = "REVIEW" }));
        var solicitud = new SolicitudCargoPasarela(ordenId, 39m, "ana@example.invalid", "tkn_test_ficticio", "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c");
        var autenticacion = new DatosAutenticacion3DS("05", "eGlk", "Y2F2dg==", "2.2.0", "9b1a2d3e");

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await cliente.ContinuarAsync(solicitud, autenticacion));
        await Assert.ThrowsAsync<ArgumentException>(async () => await cliente.ContinuarAsync(solicitud, autenticacion with { Cavv = "con espacio" }));
        desafio = false;
        var cargo = await cliente.ContinuarAsync(solicitud, autenticacion);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cargo.Id, Is.EqualTo("chr_test_3ds"));
            Assert.That(cuerpos, Has.Count.EqualTo(2));
            Assert.That(cuerpos[1], Does.Contain("\"authentication_3DS\":{\"eci\":\"05\",\"xid\":\"eGlk\",\"cavv\":\"Y2F2dg==\",\"protocolVersion\":\"2.2.0\",\"directoryServerTransactionId\":\"9b1a2d3e\"}"));
            Assert.That(cuerpos[1], Does.Contain("\"source_id\":\"tkn_test_ficticio\"").And.Contain("\"device_finger_print_id\":\"3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c\""));
            Assert.That(autenticacion.ToString(), Does.Not.Contain("Y2F2dg=="));
        }
    }

    /// <summary>Opciones de prueba con cargos habilitados.</summary>
    /// <param name="autenticacion">Contrato 3DS (opcional).</param>
    /// <returns>Las opciones.</returns>
    private static IOptions<OpcionesCulqi> OpcionesCargos(OpcionesAutenticacion3DSCulqi autenticacion = null)
    {
        return Options.Create(new OpcionesCulqi { Habilitado = true, HabilitarCargosPrueba = true, UrlBase = "https://pasarela.example.invalid/", RutaOrdenes = "v2/orders", RutaCargos = "v2/charges", ClavePrivada = "sk_test_ficticia", ClavePublica = "pk_test_ficticia", DescripcionOrden = "Plan de prueba", SegundosEspera = 5, Autenticacion3DS = autenticacion ?? new OpcionesAutenticacion3DSCulqi() });
    }

    /// <summary>Consulta el evento al proveedor con la ruta configurada y extrae la orden de forma tipada.</summary>
    [Test]
    public async Task Consultar_evento_obtiene_orden_desde_respuesta_del_proveedor()
    {
        var manejador = new ManejadorFalso
        {
            Responder = (request, _) =>
            {
                Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo("https://pasarela.example.invalid/v2/events/evt_test_123"));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = "evt_test_123", type = "order.status.changed", data = new { id = "ord_test_123" } }) });
            }
        };
        var cliente = CrearCliente(manejador, "sk_test_ficticia");

        var evento = await cliente.ConsultarEventoAsync("evt_test_123");

        Assert.That(evento.ReferenciaOrden, Is.EqualTo("ord_test_123"));
    }

    /// <summary>Interpreta los datos de devolución que Culqi puede enviar como JSON serializado.</summary>
    [Test]
    public async Task Evento_de_devolucion_extrae_el_cargo_relacionado()
    {
        var manejador = new ManejadorFalso
        {
            Responder = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { id = "evt_test_123", type = "refund.creation.succeeded", data = "{\"id\":\"ref_test_123\",\"charge_id\":\"chr_test_123\"}" })
            })
        };
        var cliente = CrearCliente(manejador, "sk_test_ficticia");

        var evento = await cliente.ConsultarEventoAsync("evt_test_123");

        Assert.That(evento.ReferenciaCargo, Is.EqualTo("chr_test_123"));
    }

    /// <summary>No se envían credenciales de producción desde este adaptador de pruebas.</summary>
    [Test]
    public async Task Rechaza_clave_de_produccion()
    {
        var manejador = new ManejadorFalso { Responder = (_, _) => throw new AssertionException("No debe llamarse al proveedor.") };
        var cliente = CrearCliente(manejador, "sk_live_ficticia");

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await cliente.ConsultarOrdenAsync("ord_test_123"));
    }

    /// <summary>El checkout está deshabilitado por defecto aunque existan credenciales de prueba.</summary>
    [Test]
    public void Checkout_no_disponible_mientras_este_deshabilitado()
    {
        var manejador = new ManejadorFalso { Responder = (_, _) => throw new AssertionException("No debe llamarse al proveedor.") };
        var opciones = Options.Create(new OpcionesCulqi { UrlBase = "https://pasarela.example.invalid/", RutaOrdenes = "v2/orders", ClavePrivada = "sk_test_ficticia", ClavePublica = "pk_test_ficticia", SegundosEspera = 5 });
        var cliente = new ClienteCulqi(new HttpClient(manejador), opciones);

        Assert.That(cliente.Disponible(), Is.False);
    }

    /// <summary>No se aceptan identificadores que modifiquen la URL del proveedor.</summary>
    [TestCase("../otra-ruta")]
    [TestCase("ord_test_123?otro=1")]
    public async Task Rechaza_identificador_invalido(string id)
    {
        var manejador = new ManejadorFalso { Responder = (_, _) => throw new AssertionException("No debe llamarse al proveedor.") };
        var cliente = CrearCliente(manejador, "sk_test_ficticia");

        await Assert.ThrowsAsync<ArgumentException>(async () => await cliente.ConsultarOrdenAsync(id));
    }

    private static ClienteCulqi CrearCliente(HttpMessageHandler manejador, string clave)
    {
        var opciones = Options.Create(new OpcionesCulqi { UrlBase = "https://pasarela.example.invalid/", RutaOrdenes = "v2/orders", RutaEventos = "v2/events", ClavePrivada = clave, SegundosEspera = 5 });

        return new ClienteCulqi(new HttpClient(manejador), opciones);
    }
}