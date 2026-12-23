using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>Solicita una sesión Izipay; no registra ni confirma pagos.</summary>
public sealed class ClienteSesionIzipay(HttpClient http, IOptions<OpcionesSesionIzipay> opciones) : IPasarelaSesionIzipay
{
    /// <inheritdoc />
    public DatosPublicosIzipay DatosPublicos()
    {
        var configuracion = opciones.Value;
        var url = Uri.TryCreate(configuracion.UrlNotificacion, UriKind.Absolute, out var notificacion) && notificacion.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(notificacion.Query) ? notificacion.ToString() : null;
        return new DatosPublicosIzipay(configuracion.CodigoComercio, string.IsNullOrWhiteSpace(configuracion.ClaveRsaPublica) ? null : configuracion.ClaveRsaPublica.Trim(), url);
    }

    /// <inheritdoc />
    public bool Disponible()
    {
        var configuracion = opciones.Value;
        return configuracion.Habilitado && Uri.TryCreate(configuracion.UrlSesion, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps
            && string.IsNullOrEmpty(url.UserInfo) && string.IsNullOrEmpty(url.Query) && string.IsNullOrEmpty(url.Fragment)
            && configuracion.SegundosEspera > 0 && configuracion.MaxBytesRespuesta > 0 && !string.IsNullOrWhiteSpace(configuracion.CodigoComercio)
            && configuracion.CodigoComercio.Length <= 15 && !string.IsNullOrWhiteSpace(configuracion.ClaveApi) && configuracion.ClaveApi.Length is >= 16 and <= 400;
    }

    /// <summary>Solicita un token de sesión de un solo uso asociado a una operación.</summary>
    /// <param name="transaccion">Identificador único de transacción.</param>
    /// <param name="orden">Número de orden aceptado por el proveedor.</param>
    /// <param name="importe">Importe esperado con dos decimales como máximo.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Token de sesión; no acredita un pago.</returns>
    public async Task<string> GenerarAsync(string transaccion, string orden, decimal importe, CancellationToken cancellationToken = default)
    {
        var configuracion = opciones.Value;
        if (!configuracion.Habilitado || !Uri.TryCreate(configuracion.UrlSesion, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(url.UserInfo) || !string.IsNullOrEmpty(url.Fragment) || !string.IsNullOrEmpty(url.Query)
            || configuracion.SegundosEspera <= 0 || configuracion.MaxBytesRespuesta <= 0
            || string.IsNullOrWhiteSpace(configuracion.CodigoComercio) || configuracion.CodigoComercio.Length > 15 || string.IsNullOrWhiteSpace(configuracion.ClaveApi) || configuracion.ClaveApi.Length is < 16 or > 400)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message089);
        }

        if (!IdentificadorValido(transaccion, 5, 40) || !IdentificadorValido(orden, 5, 15) || importe <= 0 || decimal.Round(importe, 2) != importe)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message090);
        }

        var monto = importe.ToString("F2", CultureInfo.InvariantCulture);
        if (monto.Length > 13)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message091);
        }

        using var solicitud = new HttpRequestMessage(HttpMethod.Post, url);
        solicitud.Headers.Add("transactionId", transaccion);
        solicitud.Content = JsonContent.Create(new { requestSource = "ECOMMERCE", merchantCode = configuracion.CodigoComercio, orderNumber = orden, publicKey = configuracion.ClaveApi, amount = monto });
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(configuracion.SegundosEspera));
        using var respuesta = await http.SendAsync(solicitud, HttpCompletionOption.ResponseHeadersRead, limite.Token);
        if (!respuesta.IsSuccessStatusCode)
        {
            throw new HttpRequestException(AppResponseMessages.TechnicalErrors.Message092, null, respuesta.StatusCode);
        }

        try
        {
            await respuesta.Content.LoadIntoBufferAsync(configuracion.MaxBytesRespuesta, limite.Token);
            using var documento = await JsonDocument.ParseAsync(await respuesta.Content.ReadAsStreamAsync(limite.Token), cancellationToken: limite.Token);
            var raiz = documento.RootElement;
            if (FirmaIzipay.TienePropiedadesDuplicadas(raiz))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message093);
            }

            var token = raiz.GetProperty("response").GetProperty("token").GetString();
            if (raiz.GetProperty("code").GetString() != "00" || string.IsNullOrWhiteSpace(token) || token.Length is < 255 or > 4096)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message093);
            }

            return token;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or FormatException)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message093, ex);
        }
    }

    private static bool IdentificadorValido(string valor, int minimo, int maximo)
    {
        return valor is not null && valor.Length >= minimo && valor.Length <= maximo && valor.All(char.IsAsciiLetterOrDigit);
    }
}