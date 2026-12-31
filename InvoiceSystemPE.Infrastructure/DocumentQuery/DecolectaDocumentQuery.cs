using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DocumentQuery;

/// <summary>
/// Consulta de RUC (SUNAT) y DNI (RENIEC) con el servicio de Decolecta. Lee la respuesta sin depender de un formato
/// fijo: las deserializa en un DTO tipado con los nombres de campo de Decolecta. Las respuestas se guardan en memoria
/// (<see cref="DocumentQueryOptions.CacheHours"/>). Cualquier error devuelve <c>null</c>: es solo una ayuda.
/// </summary>
public sealed class DecolectaDocumentQuery(
    HttpClient http,
    IOptions<DocumentQueryOptions> options,
    IMemoryCache cache,
    ILogger<DecolectaDocumentQuery> logger) : IDocumentQuery
{
    /// <summary>Lectura tolerante a mayúsculas y minúsculas en los nombres de campo del proveedor.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Busca el documento; <c>null</c> si no se encontró o el servicio no está disponible.</summary>
    /// <param name="documentType">Catálogo 06: 6 RUC o 1 DNI (los demás tipos no se consultan).</param>
    /// <param name="number">Número ya validado.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<DocumentData> QueryAsync(string documentType, string number, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var path = documentType switch
        {
            "6" => settings.BasicRucPath,
            "1" => settings.DniPath,
            _ => null
        };
        var token = settings.Token;
        if (path is null || string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var cacheKey = $"documento:{documentType}:{number}";
        if (cache.TryGetValue(cacheKey, out DocumentData saved))
        {
            return saved;
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(Math.Max(2, settings.WaitSeconds)));
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(settings.UrlBase), $"{path}?numero={Uri.EscapeDataString(number)}"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await http.SendAsync(request, limit.Token);
            if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
            {
                cache.Set(cacheKey, (DocumentData)null, TimeSpan.FromHours(1));
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(AppResponseMessages.TechnicalLogs.Message019, (int)response.StatusCode);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync(limit.Token);
            var decolectaResponse = JsonSerializer.Deserialize<DecolectaResponse>(content, JsonOptions);
            var data = Map(decolectaResponse, documentType);
            if (data is not null)
            {
                cache.Set(cacheKey, data, TimeSpan.FromHours(Math.Max(1, settings.CacheHours)));
            }

            return data;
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
    /// <param name="response">Respuesta deserializada de Decolecta.</param>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static DocumentData Map(DecolectaResponse response, string documentType)
    {
        var name = Clear(response?.LegalName) ?? Clear(response?.AlternateLegalName) ?? Clear(response?.FullName) ?? Clear(response?.EnglishFullName) ?? Clear(response?.Name);
        if (name is null && documentType == "1")
        {
            var parts = new[] { Clear(response?.Names) ?? Clear(response?.FirstName), Clear(response?.PaternalSurname) ?? Clear(response?.FirstLastName), Clear(response?.MaternalSurname) ?? Clear(response?.SecondLastName) };
            var joined = string.Join(' ', parts.Where(p => p is not null));
            name = joined.Length > 0 ? joined : null;
        }

        if (name is null)
        {
            return null;
        }

        var address = documentType == "6" ? Clear(response?.Address) : null;

        return new DocumentData(name, address, Clear(response?.Status), Clear(response?.Condition),
            Clear(response?.Ubigeo), Clear(response?.ZoneCode), Clear(response?.ZoneType),
            Clear(response?.District), Clear(response?.Province), Clear(response?.Department));
    }

    /// <summary>Deserializa una respuesta JSON de Decolecta para las pruebas sin realizar una llamada HTTP.</summary>
    public static DocumentData Read(string json, string documentType)
    {
        return Map(JsonSerializer.Deserialize<DecolectaResponse>(json, JsonOptions), documentType);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="text">Texto por limpiar.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Clear(string text)
    {
        var clean = string.Join(' ', (text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return clean is "" or "-" ? null : clean;
    }

    /// <summary>
    /// Respuesta de Decolecta (RUC o DNI): según el documento llegan unos u otros campos.
    /// </summary>
    public sealed class DecolectaResponse
    {
        // DTO externo: cada propiedad indica con JsonPropertyName el nombre exacto que envía Decolecta.
        /// <summary>
        /// Campo de la respuesta de Decolecta: razón social.
        /// </summary>
        [JsonPropertyName("razon_social")]
        public string LegalName { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: razón social (variante).
        /// </summary>
        [JsonPropertyName("razonSocial")]
        public string AlternateLegalName { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: nombre completo.
        /// </summary>
        [JsonPropertyName("nombre_completo")]
        public string FullName { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: nombre completo (variante).
        /// </summary>
        [JsonPropertyName("full_name")]
        public string EnglishFullName { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: nombre.
        /// </summary>
        [JsonPropertyName("nombre")]
        public string Name { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: nombres.
        /// </summary>
        [JsonPropertyName("nombres")]
        public string Names { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: nombres (variante).
        /// </summary>
        [JsonPropertyName("first_name")]
        public string FirstName { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: apellido paterno.
        /// </summary>
        [JsonPropertyName("apellido_paterno")]
        public string PaternalSurname { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: apellido paterno (variante).
        /// </summary>
        [JsonPropertyName("first_last_name")]
        public string FirstLastName { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: apellido materno.
        /// </summary>
        [JsonPropertyName("apellido_materno")]
        public string MaternalSurname { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: apellido materno (variante).
        /// </summary>
        [JsonPropertyName("second_last_name")]
        public string SecondLastName { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: dirección.
        /// </summary>
        [JsonPropertyName("direccion")]
        public string Address { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: estado del contribuyente.
        /// </summary>
        [JsonPropertyName("estado")]
        public string Status { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: condición del domicilio.
        /// </summary>
        [JsonPropertyName("condicion")]
        public string Condition { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: ubigeo.
        /// </summary>
        [JsonPropertyName("ubigeo")]
        public string Ubigeo { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: código de zona.
        /// </summary>
        [JsonPropertyName("zona_codigo")]
        public string ZoneCode { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: tipo de zona.
        /// </summary>
        [JsonPropertyName("zona_tipo")]
        public string ZoneType { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: distrito.
        /// </summary>
        [JsonPropertyName("distrito")]
        public string District { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: provincia.
        /// </summary>
        [JsonPropertyName("provincia")]
        public string Province { get; set; }
        /// <summary>
        /// Campo de la respuesta de Decolecta: departamento.
        /// </summary>
        [JsonPropertyName("departamento")]
        public string Department { get; set; }
    }
}