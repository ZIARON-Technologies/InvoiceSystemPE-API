using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
                logger.LogWarning("La consulta de documentos respondió HTTP {Estado}.", (int)respuesta.StatusCode);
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
            logger.LogWarning(ex, "No se pudo consultar el documento en el servicio externo.");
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
        var nombre = Limpiar(respuesta?.razon_social) ?? Limpiar(respuesta?.razonSocial) ?? Limpiar(respuesta?.nombre_completo) ?? Limpiar(respuesta?.full_name) ?? Limpiar(respuesta?.nombre);
        if (nombre is null && tipoDocumento == "1")
        {
            var partes = new[] { Limpiar(respuesta?.nombres) ?? Limpiar(respuesta?.first_name), Limpiar(respuesta?.apellido_paterno) ?? Limpiar(respuesta?.first_last_name), Limpiar(respuesta?.apellido_materno) ?? Limpiar(respuesta?.second_last_name) };
            var unido = string.Join(' ', partes.Where(p => p is not null));
            nombre = unido.Length > 0 ? unido : null;
        }

        if (nombre is null)
        {
            return null;
        }

        var direccion = tipoDocumento == "6" ? Limpiar(respuesta?.direccion) : null;

        return new DatosDocumento(nombre, direccion, Limpiar(respuesta?.estado), Limpiar(respuesta?.condicion),
            Limpiar(respuesta?.ubigeo), Limpiar(respuesta?.zona_codigo), Limpiar(respuesta?.zona_tipo),
            Limpiar(respuesta?.distrito), Limpiar(respuesta?.provincia), Limpiar(respuesta?.departamento));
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

    public sealed class RespuestaDecolecta
    {
        // DTO externo: los nombres se conservan exactamente como llegan desde Decolecta.
        public string razon_social { get; set; }
        public string razonSocial { get; set; }
        public string nombre_completo { get; set; }
        public string full_name { get; set; }
        public string nombre { get; set; }
        public string nombres { get; set; }
        public string first_name { get; set; }
        public string apellido_paterno { get; set; }
        public string first_last_name { get; set; }
        public string apellido_materno { get; set; }
        public string second_last_name { get; set; }
        public string direccion { get; set; }
        public string estado { get; set; }
        public string condicion { get; set; }
        public string ubigeo { get; set; }
        public string zona_codigo { get; set; }
        public string zona_tipo { get; set; }
        public string distrito { get; set; }
        public string provincia { get; set; }
        public string departamento { get; set; }
    }
}