using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat.Cdr;
using InvoiceSystemPE.Sunat.Packaging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace InvoiceSystemPE.Sunat;

/// <summary>Cliente REST configurable de GRE. Las URL y credenciales OAuth vienen de configuración segura.</summary>
public sealed class ServicioGreSunat(HttpClient http, IOptions<OpcionesGreSunat> opciones) : IServicioGreSunat
{
    public async Task<RespuestaSunat> EnviarAsync(Empresa empresa, DocumentoFirmado documento, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(empresa);
        ArgumentNullException.ThrowIfNull(documento);
        ArgumentNullException.ThrowIfNull(credenciales);

        var configuracion = opciones.Value;
        if (string.IsNullOrWhiteSpace(configuracion.UrlSeguridad) || string.IsNullOrWhiteSpace(configuracion.UrlServicio)
            || string.IsNullOrWhiteSpace(configuracion.RutaToken) || string.IsNullOrWhiteSpace(configuracion.RutaEnvio)
            || string.IsNullOrWhiteSpace(configuracion.Scope) || string.IsNullOrWhiteSpace(configuracion.ClienteId) || string.IsNullOrWhiteSpace(configuracion.ClienteSecreto))
        {
            return new RespuestaSunat(ResultadoEnvio.NoRecibido, null, "Falta configurar el servicio GRE de SUNAT.", null, [], null, 0);
        }

        var reloj = Stopwatch.StartNew();
        try
        {
            var token = await ObtenerTokenAsync(empresa, credenciales, configuracion, cancellationToken);
            if (token is null)
            {
                return new RespuestaSunat(ResultadoEnvio.NoRecibido, null, "SUNAT no autorizó las credenciales de la aplicación GRE.", null, [], null, (int)reloj.ElapsedMilliseconds);
            }

            var partes = documento.NombreArchivo.Split('-');
            if (partes.Length != 4)
            {
                return new RespuestaSunat(ResultadoEnvio.NoRecibido, null, "El identificador de la GRE no tiene el formato exigido por SUNAT.", null, [], null, (int)reloj.ElapsedMilliseconds);
            }

            var ruta = configuracion.RutaEnvio.Replace("{ruc}", empresa.Ruc, StringComparison.Ordinal).Replace("{tipo}", partes[1], StringComparison.Ordinal).Replace("{serie}", partes[2], StringComparison.Ordinal).Replace("{numero}", partes[3], StringComparison.Ordinal);
            using var solicitud = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(configuracion.UrlServicio), ruta));
            solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var zip = ArchivoZip.Comprimir(documento.NombreArchivo + ".xml", documento.Xml);
            solicitud.Content = JsonContent.Create(new
            {
                archivo = new
                {
                    nomArchivo = documento.NombreArchivo + ".zip",
                    arcGreZip = Convert.ToBase64String(zip),
                    hashZip = Convert.ToBase64String(SHA256.HashData(zip))
                }
            });
            using var respuesta = await http.SendAsync(solicitud, cancellationToken);
            var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancellationToken);
            var texto = contenido.Length == 0 ? null : System.Text.Encoding.UTF8.GetString(contenido);
            if (respuesta.IsSuccessStatusCode)
            {
                using var json = JsonDocument.Parse(texto);
                var ticket = json.RootElement.TryGetProperty("numTicket", out var numeroTicket) ? numeroTicket.GetString() : null;
                return string.IsNullOrWhiteSpace(ticket)
                    ? new RespuestaSunat(ResultadoEnvio.ErrorTemporal, null, "SUNAT recibió la GRE sin ticket; se reintentará la consulta.", texto, [], null, (int)reloj.ElapsedMilliseconds)
                    : new RespuestaSunat(ResultadoEnvio.EnProceso, ticket, "SUNAT recibió la GRE y está generando su constancia.", texto, [], null, (int)reloj.ElapsedMilliseconds);
            }

            var (codigo, mensaje) = LeerError(texto, (int)respuesta.StatusCode);
            var resultado = respuesta.StatusCode is System.Net.HttpStatusCode.RequestTimeout or System.Net.HttpStatusCode.TooManyRequests or System.Net.HttpStatusCode.ServiceUnavailable
                || (int)respuesta.StatusCode >= 500
                ? ResultadoEnvio.ErrorTemporal
                : ResultadoEnvio.Rechazado;
            return new RespuestaSunat(resultado, codigo, mensaje, texto, [], null, (int)reloj.ElapsedMilliseconds);
        }
        catch (HttpRequestException ex)
        {
            return new RespuestaSunat(ResultadoEnvio.ErrorTemporal, null, "No fue posible comunicarse con SUNAT para enviar la GRE.", ex.Message, [], null, (int)reloj.ElapsedMilliseconds);
        }
    }

    private async Task<string> ObtenerTokenAsync(Empresa empresa, CredencialesSunat credenciales, OpcionesGreSunat configuracion, CancellationToken cancellationToken)
    {
        var rutaToken = configuracion.RutaToken.Replace("{clientId}", Uri.EscapeDataString(configuracion.ClienteId), StringComparison.Ordinal);
        using var solicitud = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(configuracion.UrlSeguridad), rutaToken));
        solicitud.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["scope"] = configuracion.Scope,
            ["client_id"] = configuracion.ClienteId,
            ["client_secret"] = configuracion.ClienteSecreto,
            ["username"] = empresa.Ruc + credenciales.UsuarioSol,
            ["password"] = credenciales.ClaveSol
        });
        using var respuesta = await http.SendAsync(solicitud, cancellationToken);
        if (!respuesta.IsSuccessStatusCode)
        {
            return null;
        }

        using var documento = await JsonDocument.ParseAsync(await respuesta.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        return documento.RootElement.TryGetProperty("access_token", out var token) ? token.GetString() : null;
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<RespuestaSunat> ConsultarAsync(Empresa empresa, string ticket, CredencialesSunat credenciales, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var configuracion = opciones.Value;
        if (string.IsNullOrWhiteSpace(configuracion.UrlSeguridad) || string.IsNullOrWhiteSpace(configuracion.UrlServicio) || string.IsNullOrWhiteSpace(configuracion.RutaConsultaCdr))
        {
            return new RespuestaSunat(ResultadoEnvio.NoRecibido, null, "Falta configurar la consulta CDR GRE de SUNAT.", null, [], null, 0);
        }

        var reloj = Stopwatch.StartNew();
        try
        {
            var token = await ObtenerTokenAsync(empresa, credenciales, configuracion, cancellationToken);
            if (token is null)
            {
                return new RespuestaSunat(ResultadoEnvio.NoRecibido, null, "SUNAT no autorizó las credenciales GRE configuradas.", null, [], null, (int)reloj.ElapsedMilliseconds);
            }

            var ruta = configuracion.RutaConsultaCdr.Replace("{ticket}", Uri.EscapeDataString(ticket), StringComparison.Ordinal);
            using var solicitud = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(configuracion.UrlServicio), ruta));
            solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var respuesta = await http.SendAsync(solicitud, cancellationToken);
            var texto = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            if (!respuesta.IsSuccessStatusCode)
            {
                var (codigoError, mensajeError) = LeerError(texto, (int)respuesta.StatusCode);
                var resultado = respuesta.StatusCode is System.Net.HttpStatusCode.RequestTimeout or System.Net.HttpStatusCode.TooManyRequests or System.Net.HttpStatusCode.ServiceUnavailable || (int)respuesta.StatusCode >= 500 ? ResultadoEnvio.ErrorTemporal : ResultadoEnvio.Rechazado;
                return new RespuestaSunat(resultado, codigoError, mensajeError, texto, [], null, (int)reloj.ElapsedMilliseconds);
            }

            using var json = JsonDocument.Parse(texto);
            var raiz = json.RootElement;
            var estado = raiz.TryGetProperty("codRespuesta", out var codigo) ? codigo.GetString() : null;
            if (estado == "98")
            {
                return new RespuestaSunat(ResultadoEnvio.EnProceso, ticket, "SUNAT continúa procesando la GRE.", texto, [], null, (int)reloj.ElapsedMilliseconds);
            }

            var cdr = raiz.TryGetProperty("arcCdr", out var archivo) && !string.IsNullOrWhiteSpace(archivo.GetString()) ? Convert.FromBase64String(archivo.GetString()) : null;
            if (cdr is not null)
            {
                var (_, contenido) = ArchivoZip.ExtraerXml(cdr) ?? throw new InvalidDataException("El CDR GRE no contiene XML.");
                var constancia = LectorCdr.Leer(contenido);
                var resultadoCdr = ResultadoEnvio.Rechazado;
                if (constancia.CodigoRespuesta == 0)
                {
                    resultadoCdr = constancia.Observaciones.Count == 0 ? ResultadoEnvio.Aceptado : ResultadoEnvio.AceptadoConObservaciones;
                }

                return new RespuestaSunat(resultadoCdr, constancia.CodigoRespuesta.ToString(System.Globalization.CultureInfo.InvariantCulture), constancia.Descripcion, texto, constancia.Observaciones, cdr, (int)reloj.ElapsedMilliseconds, constancia.EnlaceQr);
            }

            var mensaje = raiz.TryGetProperty("error", out var errorGre) && errorGre.TryGetProperty("desError", out var descripcion) ? descripcion.GetString() : "SUNAT rechazó la GRE.";
            return new RespuestaSunat(ResultadoEnvio.Rechazado, "99", mensaje, texto, [], cdr, (int)reloj.ElapsedMilliseconds);
        }
        catch (HttpRequestException ex)
        {
            return new RespuestaSunat(ResultadoEnvio.ErrorTemporal, ticket, "No fue posible consultar el CDR de la GRE; se reintentará automáticamente.", ex.Message, [], null, (int)reloj.ElapsedMilliseconds);
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException or System.Xml.XmlException)
        {
            return new RespuestaSunat(ResultadoEnvio.ErrorTemporal, ticket, "SUNAT devolvió un CDR que no se pudo interpretar; se reintentará automáticamente.", ex.Message, [], null, (int)reloj.ElapsedMilliseconds);
        }
    }

    private static (string Codigo, string Mensaje) LeerError(string contenido, int estadoHttp)
    {
        if (string.IsNullOrWhiteSpace(contenido))
        {
            return (estadoHttp.ToString(System.Globalization.CultureInfo.InvariantCulture), $"SUNAT devolvió el error HTTP {estadoHttp}.");
        }

        try
        {
            using var documento = JsonDocument.Parse(contenido);
            var raiz = documento.RootElement;
            var codigo = raiz.TryGetProperty("cod", out var cod) ? cod.GetString() : null;
            var mensaje = raiz.TryGetProperty("msg", out var msg) ? msg.GetString() : null;
            return (codigo ?? estadoHttp.ToString(System.Globalization.CultureInfo.InvariantCulture), mensaje ?? "SUNAT rechazó la GRE.");
        }
        catch (JsonException)
        {
            return (estadoHttp.ToString(System.Globalization.CultureInfo.InvariantCulture), "SUNAT rechazó la GRE.");
        }
    }
}