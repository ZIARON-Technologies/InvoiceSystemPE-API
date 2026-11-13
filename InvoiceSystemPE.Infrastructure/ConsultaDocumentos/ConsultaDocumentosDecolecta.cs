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
/// fijo: acepta los nombres de campo en snake_case de Decolecta (<c>razon_social</c>, <c>full_name</c>…) y en
/// camelCase de la versión anterior (<c>razonSocial</c>, <c>nombreCompleto</c>…). Las respuestas se guardan en memoria
/// (<see cref="OpcionesConsultaDocumentos.HorasCache"/>). Cualquier error devuelve <c>null</c>: es solo una ayuda.
/// </summary>
public sealed class ConsultaDocumentosDecolecta(
    HttpClient http,
    IOptions<OpcionesConsultaDocumentos> opciones,
    IMemoryCache cache,
    ILogger<ConsultaDocumentosDecolecta> logger) : IConsultaDocumentos
{
    private static readonly string[] CamposNombre = ["razon_social", "razonSocial", "full_name", "nombre_completo", "nombreCompleto", "nombre"];
    private static readonly string[] CamposDireccion = ["direccion", "direccion_completa", "domicilio_fiscal"];

    /// <inheritdoc />
    public async Task<DatosDocumento?> ConsultarAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default)
    {
        var ruta = tipoDocumento switch
        {
            "6" => "v1/sunat/ruc",
            "1" => "v1/reniec/dni",
            _ => null
        };
        var token = opciones.Value.Token;
        if (ruta is null || string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var clave = $"documento:{tipoDocumento}:{numero}";
        if (cache.TryGetValue(clave, out DatosDocumento? guardado))
        {
            return guardado;
        }

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(Math.Max(2, opciones.Value.SegundosEspera)));
        try
        {
            using var peticion = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(opciones.Value.UrlBase), $"{ruta}?numero={Uri.EscapeDataString(numero)}"));
            peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var respuesta = await http.SendAsync(peticion, limite.Token);
            if (respuesta.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
            {
                cache.Set(clave, (DatosDocumento?)null, TimeSpan.FromHours(1));
                return null;
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning("La consulta de documentos respondió HTTP {Estado}.", (int)respuesta.StatusCode);
                return null;
            }

            using var json = await JsonDocument.ParseAsync(await respuesta.Content.ReadAsStreamAsync(limite.Token), cancellationToken: limite.Token);
            var datos = Leer(json.RootElement, tipoDocumento);
            if (datos is not null)
            {
                cache.Set(clave, datos, TimeSpan.FromHours(Math.Max(1, opciones.Value.HorasCache)));
            }

            return datos;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "No se pudo consultar el documento en el servicio externo.");
            return null;
        }
    }

    /// <summary>Extrae nombre, dirección, estado y condición de la respuesta (también para las pruebas).</summary>
    public static DatosDocumento? Leer(JsonElement raiz, string tipoDocumento)
    {
        if (raiz.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var nombre = Texto(raiz, CamposNombre);
        if (nombre is null && tipoDocumento == "1")
        {
            // RENIEC por partes: nombres y apellidos.
            var partes = new[] { Texto(raiz, ["first_name", "nombres"]), Texto(raiz, ["first_last_name", "apellidoPaterno", "apellido_paterno"]), Texto(raiz, ["second_last_name", "apellidoMaterno", "apellido_materno"]) };
            var unido = string.Join(' ', partes.Where(p => p is not null));
            nombre = unido.Length > 0 ? unido : null;
        }

        if (nombre is null)
        {
            return null;
        }

        var direccion = tipoDocumento == "6" ? Texto(raiz, CamposDireccion) : null;
        if (direccion is "-" or "")
        {
            direccion = null;
        }

        return new DatosDocumento(nombre, direccion, Texto(raiz, ["estado"]), Texto(raiz, ["condicion"]));
    }

    private static string? Texto(JsonElement raiz, string[] campos)
    {
        foreach (var campo in campos)
        {
            if (raiz.TryGetProperty(campo, out var valor) && valor.ValueKind == JsonValueKind.String)
            {
                var texto = string.Join(' ', valor.GetString()!.Split(' ', StringSplitOptions.RemoveEmptyEntries));
                if (texto.Length > 0)
                {
                    return texto;
                }
            }
        }

        return null;
    }
}