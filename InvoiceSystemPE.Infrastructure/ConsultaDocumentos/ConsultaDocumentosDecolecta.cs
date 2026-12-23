using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Infrastructure.ConsultaDocumentos;

/// <summary>
/// Consulta de RUC (SUNAT) y DNI (RENIEC) con el servicio de Decolecta. Lee la respuesta sin depender de un formato
/// fijo: las deserializa en un DTO tipado con los nombres de campo de Decolecta. Las respuestas se guardan en memoria
/// (<see cref="OpcionesConsultaDocumentos.HorasCache"/>). Cualquier error devuelve <c>null</c>: es solo una ayuda.
/// </summary>
public sealed class ConsultaDocumentosDecolecta(
    HttpClient http,
    IOptions<OpcionesConsultaDocumentos> opciones,
    IMemoryCache cache,
    ILogger<ConsultaDocumentosDecolecta> logger) : IConsultaDocumentos
{
    /// <summary>Lectura tolerante a mayúsculas y minúsculas en los nombres de campo del proveedor.</summary>
    private static readonly JsonSerializerOptions OpcionesJson = new() { PropertyNameCaseInsensitive = true };

    /// <inheritdoc />
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<DatosDocumento> ConsultarAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default)
    {
        var configuracion = opciones.Value;
        var ruta = tipoDocumento switch
        {
            "6" => configuracion.RutaRucBasico,
            "1" => configuracion.RutaDni,
            _ => null
        };
        var token = configuracion.Token;
        if (ruta is null || string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var clave = $"documento:{tipoDocumento}:{numero}";
        if (cache.TryGetValue(clave, out DatosDocumento guardado))
        {
            return guardado;
        }

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(Math.Max(2, configuracion.SegundosEspera)));
        try
        {
            using var peticion = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(configuracion.UrlBase), $"{ruta}?numero={Uri.EscapeDataString(numero)}"));
            peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var respuesta = await http.SendAsync(peticion, limite.Token);
            if (respuesta.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
            {
                cache.Set(clave, (DatosDocumento)null, TimeSpan.FromHours(1));
                return null;
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning(AppResponseMessages.TechnicalLogs.Message019, (int)respuesta.StatusCode);
                return null;
            }

            var contenido = await respuesta.Content.ReadAsStringAsync(limite.Token);
            var respuestaDecolecta = JsonSerializer.Deserialize<RespuestaDecolecta>(contenido, OpcionesJson);
            var datos = Mapear(respuestaDecolecta, tipoDocumento);
            if (datos is not null)
            {
                cache.Set(clave, datos, TimeSpan.FromHours(Math.Max(1, configuracion.HorasCache)));
            }

            return datos;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, AppResponseMessages.TechnicalLogs.Message020);
            return null;
        }
    }

    /// <summary>
    /// Convierte el DTO de Decolecta al contrato independiente del proveedor.
    /// </summary>
    /// <param name="respuesta">Respuesta deserializada de Decolecta.</param>
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static DatosDocumento Mapear(RespuestaDecolecta respuesta, string tipoDocumento)
    {
        var nombre = Limpiar(respuesta?.RazonSocial) ?? Limpiar(respuesta?.RazonSocialAlterna) ?? Limpiar(respuesta?.NombreCompleto) ?? Limpiar(respuesta?.FullName) ?? Limpiar(respuesta?.Nombre);
        if (nombre is null && tipoDocumento == "1")
        {
            var partes = new[] { Limpiar(respuesta?.Nombres) ?? Limpiar(respuesta?.FirstName), Limpiar(respuesta?.ApellidoPaterno) ?? Limpiar(respuesta?.FirstLastName), Limpiar(respuesta?.ApellidoMaterno) ?? Limpiar(respuesta?.SecondLastName) };
            var unido = string.Join(' ', partes.Where(p => p is not null));
            nombre = unido.Length > 0 ? unido : null;
        }

        if (nombre is null)
        {
            return null;
        }

        var direccion = tipoDocumento == "6" ? Limpiar(respuesta?.Direccion) : null;

        return new DatosDocumento(nombre, direccion, Limpiar(respuesta?.Estado), Limpiar(respuesta?.Condicion),
            Limpiar(respuesta?.Ubigeo), Limpiar(respuesta?.ZonaCodigo), Limpiar(respuesta?.ZonaTipo),
            Limpiar(respuesta?.Distrito), Limpiar(respuesta?.Provincia), Limpiar(respuesta?.Departamento));
    }

    /// <summary>Deserializa una respuesta JSON de Decolecta para las pruebas sin realizar una llamada HTTP.</summary>
    public static DatosDocumento Leer(string json, string tipoDocumento)
    {
        return Mapear(JsonSerializer.Deserialize<RespuestaDecolecta>(json, OpcionesJson), tipoDocumento);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="texto">Texto por limpiar.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Limpiar(string texto)
    {
        var limpio = string.Join(' ', (texto ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return limpio is "" or "-" ? null : limpio;
    }

    /// <summary>
    /// Respuesta de Decolecta (RUC o DNI): según el documento llegan unos u otros campos.
    /// </summary>
    public sealed class RespuestaDecolecta
    {
        // DTO externo: cada propiedad indica con JsonPropertyName el nombre exacto que envía Decolecta.
        [JsonPropertyName("razon_social")]
        public string RazonSocial { get; set; }
        [JsonPropertyName("razonSocial")]
        public string RazonSocialAlterna { get; set; }
        [JsonPropertyName("nombre_completo")]
        public string NombreCompleto { get; set; }
        [JsonPropertyName("full_name")]
        public string FullName { get; set; }
        [JsonPropertyName("nombre")]
        public string Nombre { get; set; }
        [JsonPropertyName("nombres")]
        public string Nombres { get; set; }
        [JsonPropertyName("first_name")]
        public string FirstName { get; set; }
        [JsonPropertyName("apellido_paterno")]
        public string ApellidoPaterno { get; set; }
        [JsonPropertyName("first_last_name")]
        public string FirstLastName { get; set; }
        [JsonPropertyName("apellido_materno")]
        public string ApellidoMaterno { get; set; }
        [JsonPropertyName("second_last_name")]
        public string SecondLastName { get; set; }
        [JsonPropertyName("direccion")]
        public string Direccion { get; set; }
        [JsonPropertyName("estado")]
        public string Estado { get; set; }
        [JsonPropertyName("condicion")]
        public string Condicion { get; set; }
        [JsonPropertyName("ubigeo")]
        public string Ubigeo { get; set; }
        [JsonPropertyName("zona_codigo")]
        public string ZonaCodigo { get; set; }
        [JsonPropertyName("zona_tipo")]
        public string ZonaTipo { get; set; }
        [JsonPropertyName("distrito")]
        public string Distrito { get; set; }
        [JsonPropertyName("provincia")]
        public string Provincia { get; set; }
        [JsonPropertyName("departamento")]
        public string Departamento { get; set; }
    }
}