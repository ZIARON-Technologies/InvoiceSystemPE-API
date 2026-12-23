using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>Cliente del API de órdenes de Culqi, restringido a credenciales de prueba.</summary>
public sealed class ClienteCulqi(HttpClient http, IOptions<OpcionesCulqi> opciones) : IPasarelaOrdenes, IPasarelaEventos, IPasarelaCargos, IPasarelaCargosRecurrentes
{
    /// <inheritdoc />
    public bool Disponible()
    {
        // El checkout permanece cerrado hasta completar y validar la conciliación y activación del plan.
        if (!opciones.Value.Habilitado)
        {
            return false;
        }

        try
        {
            using var solicitud = CrearSolicitud(HttpMethod.Get, null);

            return opciones.Value.ClavePublica?.StartsWith("pk_test_", StringComparison.Ordinal) == true && opciones.Value.DescripcionOrden?.Trim().Length is >= 5 and <= 80;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public string ClavePublica()
    {
        return Disponible() ? opciones.Value.ClavePublica : null;
    }

    /// <inheritdoc />
    public async Task<OrdenPasarela> CrearAsync(SolicitudOrdenPasarela solicitud, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (solicitud.Importe <= 0 || decimal.Round(solicitud.Importe, 2) != solicitud.Importe)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message064, nameof(solicitud));
        }

        var centimos = checked((long)(solicitud.Importe * 100));
        var numero = solicitud.OrdenId.ToString("N");
        var descripcion = opciones.Value.DescripcionOrden?.Trim();
        if (descripcion?.Length is not (>= 5 and <= 80))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message065);
        }

        var datos = new DatosOrdenCulqi(centimos, "PEN", descripcion, numero, new PagadorCulqi(solicitud.Nombres, solicitud.Apellidos, solicitud.Correo, solicitud.Telefono), new DateTimeOffset(DateTime.SpecifyKind(solicitud.ExpiraEl, DateTimeKind.Utc)).ToUnixTimeSeconds(), true);
        var orden = await CrearOrdenAsync(datos, cancellationToken);

        return new OrdenPasarela(orden.Id, orden.Centimos, orden.Moneda, orden.Numero, orden.Estado);
    }

    /// <summary>Crea una orden en Culqi. Ante un fallo ambiguo, el llamador debe conciliar antes de reintentar.</summary>
    /// <param name="datos">Datos del pedido sin información de tarjeta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Orden preparada para pago, todavía no pagada.</returns>
    public async Task<OrdenCulqi> CrearOrdenAsync(DatosOrdenCulqi datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (datos.Centimos <= 0 || string.IsNullOrWhiteSpace(datos.Moneda) || string.IsNullOrWhiteSpace(datos.Numero) || datos.Numero.Length > 36 || datos.Pagador is null || datos.ExpiraUnix <= DateTimeOffset.UtcNow.ToUnixTimeSeconds() || !datos.Confirmar)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message066, nameof(datos));
        }

        using var solicitud = CrearSolicitud(HttpMethod.Post, null);
        solicitud.Content = JsonContent.Create(datos);

        return await EnviarAsync(solicitud, cancellationToken);
    }

    /// <summary>Consulta una orden directamente al proveedor antes de aplicar cualquier cambio de estado.</summary>
    /// <param name="id">Identificador de la orden del proveedor.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Estado informado por Culqi; debe verificarse importe, moneda e identidad de la orden.</returns>
    public async Task<OrdenCulqi> ConsultarOrdenAsync(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 100 || id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message067, nameof(id));
        }

        using var solicitud = CrearSolicitud(HttpMethod.Get, id);

        return await EnviarAsync(solicitud, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<OrdenPasarela> ConsultarAsync(string referencia, CancellationToken cancellationToken = default)
    {
        var orden = await ConsultarOrdenAsync(referencia, cancellationToken);

        return new OrdenPasarela(orden.Id, orden.Centimos, orden.Moneda, orden.Numero, orden.Estado);
    }

    /// <inheritdoc />
    public async Task<EventoPasarela> ConsultarEventoAsync(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id) || !id.StartsWith("evt_test_", StringComparison.Ordinal) || id.Length > 100 || id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message068, nameof(id));
        }

        if (string.IsNullOrWhiteSpace(opciones.Value.RutaEventos))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message069);
        }

        using var solicitud = CrearSolicitud(HttpMethod.Get, id, opciones.Value.RutaEventos);
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(opciones.Value.SegundosEspera));
        using var respuesta = await http.SendAsync(solicitud, HttpCompletionOption.ResponseHeadersRead, limite.Token);
        if (!respuesta.IsSuccessStatusCode)
        {
            throw new HttpRequestException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message010, (object)((int)respuesta.StatusCode)), null, respuesta.StatusCode);
        }

        try
        {
            using var documento = await JsonDocument.ParseAsync(await respuesta.Content.ReadAsStreamAsync(limite.Token), cancellationToken: limite.Token);
            var raiz = documento.RootElement;
            var eventoId = raiz.GetProperty("id").GetString();
            var tipo = raiz.GetProperty("type").GetString();
            var datos = raiz.GetProperty("data");
            using var datosTexto = datos.ValueKind == JsonValueKind.String ? JsonDocument.Parse(datos.GetString()) : null;
            var objeto = datosTexto?.RootElement ?? datos;
            var referencia = objeto.GetProperty("id").GetString();
            var referenciaCargo = objeto.TryGetProperty("charge_id", out var campoCargo) && campoCargo.ValueKind == JsonValueKind.String ? campoCargo.GetString() : null;
            if (eventoId != id || string.IsNullOrWhiteSpace(tipo) || string.IsNullOrWhiteSpace(referencia))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message070);
            }

            return new EventoPasarela(eventoId, tipo, referencia, referenciaCargo);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message071, ex);
        }
    }

    bool IPasarelaCargos.Disponible()
    {
        if (!opciones.Value.HabilitarCargosPrueba || string.IsNullOrWhiteSpace(opciones.Value.RutaCargos))
        {
            return false;
        }

        return Disponible();
    }

    async Task<CargoPasarela> IPasarelaCargos.CrearAsync(SolicitudCargoPasarela solicitud, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (!((IPasarelaCargos)this).Disponible())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message072);
        }

        var token = solicitud.Token;
        if (solicitud.OrdenId == Guid.Empty || solicitud.Importe <= 0 || decimal.Round(solicitud.Importe, 2) != solicitud.Importe || string.IsNullOrWhiteSpace(solicitud.Correo) || solicitud.Correo.Length > 50
            || string.IsNullOrWhiteSpace(token) || token.Length > 100 || !(token.StartsWith("tkn_test_", StringComparison.Ordinal) || token.StartsWith("ype_test_", StringComparison.Ordinal))
            || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message073, nameof(solicitud));
        }

        var dispositivo = solicitud.DispositivoId;
        if (dispositivo is not null && (dispositivo.Length is 0 or > 100 || dispositivo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message074, nameof(solicitud));
        }

        return await CrearCargoFuenteAsync(solicitud.OrdenId, solicitud.Importe, solicitud.Correo, token, dispositivo, null, cancellationToken);
    }

    /// <inheritdoc />
    bool IPasarelaCargos.AutenticacionDisponible()
    {
        return opciones.Value.Autenticacion3DS?.Configurada() == true && ((IPasarelaCargos)this).Disponible();
    }

    /// <inheritdoc />
    async Task<CargoPasarela> IPasarelaCargos.ContinuarAsync(SolicitudCargoPasarela solicitud, DatosAutenticacion3DS autenticacion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (!((IPasarelaCargos)this).AutenticacionDisponible())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message075);
        }

        if (autenticacion?.FormatoValido() != true || string.IsNullOrEmpty(solicitud.DispositivoId))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message076, nameof(autenticacion));
        }

        // Valida token, importe, correo y dispositivo con las mismas reglas del primer cargo.
        var token = solicitud.Token;
        if (solicitud.OrdenId == Guid.Empty || solicitud.Importe <= 0 || decimal.Round(solicitud.Importe, 2) != solicitud.Importe || string.IsNullOrWhiteSpace(solicitud.Correo) || solicitud.Correo.Length > 50
            || string.IsNullOrWhiteSpace(token) || token.Length > 100 || !(token.StartsWith("tkn_test_", StringComparison.Ordinal) || token.StartsWith("ype_test_", StringComparison.Ordinal))
            || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_') || solicitud.DispositivoId.Length > 100 || solicitud.DispositivoId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message073, nameof(solicitud));
        }

        return await CrearCargoFuenteAsync(solicitud.OrdenId, solicitud.Importe, solicitud.Correo, token, solicitud.DispositivoId, autenticacion, cancellationToken);
    }

    bool IPasarelaCargosRecurrentes.Disponible()
    {
        return opciones.Value.HabilitarCargosRecurrentesPrueba && ((IPasarelaCargos)this).Disponible();
    }

    async Task<CargoPasarela> IPasarelaCargosRecurrentes.CrearAsync(SolicitudCargoRecurrentePasarela solicitud, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (!((IPasarelaCargosRecurrentes)this).Disponible())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message077);
        }

        var referencia = solicitud.Tarjeta;
        if (solicitud.OrdenId == Guid.Empty || solicitud.Importe <= 0 || decimal.Round(solicitud.Importe, 2) != solicitud.Importe || string.IsNullOrWhiteSpace(solicitud.Correo) || solicitud.Correo.Length > 50
            || referencia?.StartsWith("crd_test_", StringComparison.Ordinal) != true || referencia.Length <= 9 || referencia.Length > 100 || referencia.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message078, nameof(solicitud));
        }

        return await CrearCargoFuenteAsync(solicitud.OrdenId, solicitud.Importe, solicitud.Correo, referencia, null, null, cancellationToken);
    }

    private async Task<CargoPasarela> CrearCargoFuenteAsync(Guid ordenId, decimal importe, string correo, string fuente, string dispositivo, DatosAutenticacion3DS autenticacion, CancellationToken cancellationToken)
    {
        var centimos = checked((long)(importe * 100));
        if (centimos is < 100 or > 9999900)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message079, nameof(importe));
        }

        using var solicitud = CrearSolicitud(HttpMethod.Post, null, opciones.Value.RutaCargos);
        var metadatos = new { order_id = ordenId.ToString("N") };
        var descripcion = opciones.Value.DescripcionOrden.Trim();
        // antifraud_details.device_finger_print_id y authentication_3DS {eci, xid, cavv, protocolVersion,
        // directoryServerTransactionId}: nombres documentados en el uso de la librería Culqi3DS.
        if (autenticacion is not null)
        {
            var autenticacion3Ds = new { eci = autenticacion.Eci, xid = autenticacion.Xid, cavv = autenticacion.Cavv, protocolVersion = autenticacion.VersionProtocolo, directoryServerTransactionId = autenticacion.IdTransaccionServidorDirectorio };
            solicitud.Content = JsonContent.Create(new { amount = centimos, currency_code = "PEN", email = correo, source_id = fuente, capture = true, description = descripcion, metadata = metadatos, antifraud_details = new { device_finger_print_id = dispositivo }, authentication_3DS = autenticacion3Ds });
        }
        else
        {
            solicitud.Content = dispositivo is null
                ? JsonContent.Create(new { amount = centimos, currency_code = "PEN", email = correo, source_id = fuente, capture = true, description = descripcion, metadata = metadatos })
                : JsonContent.Create(new { amount = centimos, currency_code = "PEN", email = correo, source_id = fuente, capture = true, description = descripcion, metadata = metadatos, antifraud_details = new { device_finger_print_id = dispositivo } });
        }

        // Solo el primer cargo puede reconocerse como desafío; en la continuación, otro desafío es un resultado incierto.
        return await EnviarCargoAsync(solicitud, true, ordenId, centimos, autenticacion is null && dispositivo is not null, cancellationToken);
    }

    async Task<CargoPasarela> IPasarelaCargos.ConsultarAsync(string id, CancellationToken cancellationToken)
    {
        if (!((IPasarelaCargos)this).Disponible() || string.IsNullOrWhiteSpace(id) || !id.StartsWith("chr_test_", StringComparison.Ordinal) || id.Length > 100 || id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message080, nameof(id));
        }

        using var solicitud = CrearSolicitud(HttpMethod.Get, id, opciones.Value.RutaCargos);
        var cargo = await EnviarCargoAsync(solicitud, false, null, null, false, cancellationToken);
        if (cargo.Id != id)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message081);
        }

        return cargo;
    }
#pragma warning disable S3776
    private async Task<CargoPasarela> EnviarCargoAsync(HttpRequestMessage solicitud, bool creacion, Guid? ordenEsperada, long? centimosEsperados, bool reconocerDesafio, CancellationToken cancellationToken)
#pragma warning restore S3776
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(opciones.Value.SegundosEspera));
        using var respuesta = await http.SendAsync(solicitud, HttpCompletionOption.ResponseHeadersRead, limite.Token);
        // La documentación de Culqi se contradice sobre si 200 o 201 significa «cargo creado» o «requiere 3DS». Por eso al
        // crear no se confía en el código: solo un objeto cargo completo y de la misma orden cuenta como creado (y aun así
        // el pago se confirma después consultando el cargo); cualquier otro cuerpo con 200 o 201 se trata como «requiere
        // 3DS» y deja el intento en resultado desconocido, sin reenviar.
        if (!respuesta.IsSuccessStatusCode || creacion && respuesta.StatusCode is not (System.Net.HttpStatusCode.OK or System.Net.HttpStatusCode.Created))
        {
            throw new HttpRequestException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message010, (object)((int)respuesta.StatusCode)), null, respuesta.StatusCode);
        }

        try
        {
            var cuerpo = await respuesta.Content.ReadAsStringAsync(limite.Token);
            if (reconocerDesafio && EsDesafioConfirmado((int)respuesta.StatusCode, cuerpo))
            {
                throw new DesafioAutenticacionException();
            }

            var cargo = JsonSerializer.Deserialize<CargoCulqi>(cuerpo);
            if (cargo is null || string.IsNullOrWhiteSpace(cargo.Id) || !cargo.Id.StartsWith("chr_test_", StringComparison.Ordinal) || cargo.Centimos is null or <= 0
                || cargo.CentimosActuales is null or < 0 || cargo.CentimosDevueltos is null or < 0 || cargo.Capturado is null || cargo.Pagado is null || cargo.EnDisputa is null
                || cargo.Moneda != "PEN" || !Guid.TryParseExact(cargo.Metadata?.OrdenId, "N", out var ordenId))
            {
                throw new InvalidOperationException(creacion ? AppResponseMessages.ProviderMessages.AdditionalAuthentication : AppResponseMessages.ProviderMessages.IncompleteCharge);
            }

            if (creacion && (ordenId != ordenEsperada || cargo.Centimos != centimosEsperados))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message082);
            }

            return new CargoPasarela(cargo.Id, cargo.Centimos.Value, cargo.CentimosActuales.Value, cargo.Moneda, ordenId, cargo.Capturado.Value, cargo.Pagado.Value, cargo.EnDisputa.Value, cargo.CentimosDevueltos.Value);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message083, ex);
        }
    }

    /// <summary>
    /// Reconoce un desafío 3DS solo con el contrato configurado: mismo código HTTP, la propiedad indicadora con el valor
    /// exacto y ningún identificador de cargo en el cuerpo. Sin contrato configurado nunca lo reconoce.
    /// </summary>
    /// <param name="codigo">Código HTTP recibido.</param>
    /// <param name="cuerpo">Cuerpo recibido (no se registra).</param>
    /// <returns>Verdadero si es un desafío confirmado.</returns>
    private bool EsDesafioConfirmado(int codigo, string cuerpo)
    {
        var contrato = opciones.Value.Autenticacion3DS;
        if (contrato?.Configurada() != true || codigo != contrato.CodigoHttpDesafio || string.IsNullOrEmpty(cuerpo))
        {
            return false;
        }

        try
        {
            using var documento = JsonDocument.Parse(cuerpo);
            var raiz = documento.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object || raiz.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString()?.StartsWith("chr_", StringComparison.Ordinal) == true)
            {
                return false;
            }

            return raiz.TryGetProperty(contrato.CampoIndicador, out var indicador) && indicador.ValueKind == JsonValueKind.String && indicador.GetString() == contrato.ValorIndicador;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private HttpRequestMessage CrearSolicitud(HttpMethod metodo, string id, string rutaAlternativa = null)
    {
        var configuracion = opciones.Value;
        if (!Uri.TryCreate(configuracion.UrlBase, UriKind.Absolute, out var baseUri) || baseUri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(baseUri.UserInfo) || !string.IsNullOrEmpty(baseUri.Query) || !string.IsNullOrEmpty(baseUri.Fragment)
            || string.IsNullOrWhiteSpace(configuracion.RutaOrdenes) || Uri.TryCreate(configuracion.RutaOrdenes, UriKind.Absolute, out _) || configuracion.RutaOrdenes.Contains('\\') || configuracion.RutaOrdenes.Contains('?') || configuracion.RutaOrdenes.Contains('#')
            || string.IsNullOrWhiteSpace(configuracion.ClavePrivada) || !configuracion.ClavePrivada.StartsWith("sk_test_", StringComparison.Ordinal) || configuracion.SegundosEspera <= 0)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message084);
        }

        var ruta = (rutaAlternativa ?? configuracion.RutaOrdenes).TrimEnd('/');
        if (string.IsNullOrWhiteSpace(ruta) || Uri.TryCreate(ruta, UriKind.Absolute, out _) || ruta.Contains('\\') || ruta.Contains('?') || ruta.Contains('#'))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message085);
        }
        var uri = new Uri(baseUri, id is null ? ruta : $"{ruta}/{Uri.EscapeDataString(id)}");
        if (uri.Scheme != baseUri.Scheme || uri.Host != baseUri.Host || uri.Port != baseUri.Port)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message086);
        }

        var solicitud = new HttpRequestMessage(metodo, uri);
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", configuracion.ClavePrivada);

        return solicitud;
    }

    private async Task<OrdenCulqi> EnviarAsync(HttpRequestMessage solicitud, CancellationToken cancellationToken)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(opciones.Value.SegundosEspera));
        using var respuesta = await http.SendAsync(solicitud, HttpCompletionOption.ResponseHeadersRead, limite.Token);
        if (!respuesta.IsSuccessStatusCode)
        {
            throw new HttpRequestException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message010, (object)((int)respuesta.StatusCode)), null, respuesta.StatusCode);
        }

        try
        {
            var orden = await respuesta.Content.ReadFromJsonAsync<OrdenCulqi>(cancellationToken: limite.Token);
            if (orden is null || string.IsNullOrWhiteSpace(orden.Id) || string.IsNullOrWhiteSpace(orden.Numero) || string.IsNullOrWhiteSpace(orden.Estado) || string.IsNullOrWhiteSpace(orden.Moneda) || orden.Centimos <= 0)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message087);
            }

            return orden;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message088, ex);
        }
    }
}