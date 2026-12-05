using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>Adaptador de clientes y tarjetas Culqi limitado a pruebas y deshabilitado por defecto.</summary>
public sealed class ClienteTarjetasCulqi(HttpClient http, IOptions<OpcionesCulqi> opciones) : IPasarelaTarjetas
{
    /// <inheritdoc />
    public bool Disponible()
    {
        var o = opciones.Value;
        return o.HabilitarTarjetasPrueba && o.ClavePrivada?.StartsWith("sk_test_", StringComparison.Ordinal) == true && o.SegundosEspera > 0
            && Uri.TryCreate(o.UrlBase, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment)
            && RutaValida(o.RutaClientes) && RutaValida(o.RutaTarjetas);
    }

    /// <inheritdoc />
    public async Task<string> CrearClienteAsync(DatosClientePasarela datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (new[] { datos.Nombres, datos.Apellidos, datos.Correo, datos.Direccion, datos.Ciudad, datos.CodigoPais, datos.Telefono }.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 200))
        {
            throw new ArgumentException("Los datos de contacto del cliente están incompletos.", nameof(datos));
        }

        using var respuesta = await EnviarAsync(opciones.Value.RutaClientes, new { first_name = datos.Nombres, last_name = datos.Apellidos, email = datos.Correo, address = datos.Direccion, address_city = datos.Ciudad, country_code = datos.CodigoPais, phone_number = datos.Telefono }, cancellationToken);
        var id = Campo(respuesta.RootElement, "id");
        return IdValido(id, "cus_test_") ? id : throw new InvalidOperationException("La pasarela devolvió un cliente de prueba inválido.");
    }

    /// <inheritdoc />
    public async Task<TarjetaPasarela> CrearTarjetaAsync(string clienteId, string tokenTemporal, CancellationToken cancellationToken = default)
    {
        if (!IdValido(clienteId, "cus_test_") || !IdValido(tokenTemporal, "tkn_test_"))
        {
            throw new ArgumentException("El cliente o token temporal de prueba no son válidos.");
        }

        using var respuesta = await EnviarAsync(opciones.Value.RutaTarjetas, new { customer_id = clienteId, token_id = tokenTemporal }, cancellationToken);
        var raiz = respuesta.RootElement;
        var id = Campo(raiz, "id");
        var cliente = Campo(raiz, "customer_id");
        var token = DatosTarjeta(raiz);
        var ultimos = Campo(token, "last_four");
        var marca = token.ValueKind == JsonValueKind.Object && token.TryGetProperty("iin", out var iin) ? Campo(iin, "card_brand") : null;
        if (!IdValido(id, "crd_test_") || cliente != clienteId || ultimos?.Length != 4 || !ultimos.All(char.IsAsciiDigit) || string.IsNullOrWhiteSpace(marca) || marca.Length > 40)
        {
            throw new InvalidOperationException("La pasarela devolvió una tarjeta de prueba incompleta o no coincidente.");
        }

        return new TarjetaPasarela(id, clienteId, marca, ultimos);
    }

    /// <inheritdoc />
    public async Task<TarjetaPasarela> ConsultarTarjetaAsync(string tarjetaId, CancellationToken cancellationToken = default)
    {
        if (!IdValido(tarjetaId, "crd_test_"))
        {
            throw new ArgumentException("La referencia de tarjeta de prueba no es válida.", nameof(tarjetaId));
        }

        if (!Disponible())
        {
            throw new InvalidOperationException("La integración de tarjetas de prueba no está disponible.");
        }

        using var respuesta = await EnviarAsync(opciones.Value.RutaTarjetas.TrimEnd('/') + "/" + tarjetaId, null, cancellationToken, HttpMethod.Get);
        var raiz = respuesta.RootElement;
        var id = Campo(raiz, "id");
        var cliente = Campo(raiz, "customer_id");
        var token = DatosTarjeta(raiz);
        var ultimos = Campo(token, "last_four");
        var marca = token.ValueKind == JsonValueKind.Object && token.TryGetProperty("iin", out var iin) ? Campo(iin, "card_brand") : null;
        if (id != tarjetaId || !IdValido(cliente, "cus_test_") || !raiz.TryGetProperty("active", out var activa) || activa.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
            || ultimos?.Length != 4 || !ultimos.All(char.IsAsciiDigit) || string.IsNullOrWhiteSpace(marca) || marca.Length > 40)
        {
            throw new InvalidOperationException("La tarjeta consultada tiene datos incompletos o no coincidentes.");
        }

        return new TarjetaPasarela(id, cliente, marca, ultimos, activa.GetBoolean());
    }

    /// <inheritdoc />
    public async Task EliminarTarjetaAsync(string tarjetaId, CancellationToken cancellationToken = default)
    {
        if (!IdValido(tarjetaId, "crd_test_"))
        {
            throw new ArgumentException("La referencia de tarjeta de prueba no es válida.", nameof(tarjetaId));
        }

        if (!Disponible())
        {
            throw new InvalidOperationException("La integración de tarjetas de prueba no está disponible.");
        }

        var baseUri = new Uri(opciones.Value.UrlBase);
        // Las rutas HTTP usan '/', independientemente del separador del sistema de archivos.
#pragma warning disable S1075
        var uri = new Uri(baseUri, opciones.Value.RutaTarjetas.TrimEnd('/') + "/" + tarjetaId);
#pragma warning restore S1075
        if (uri.Scheme != baseUri.Scheme || uri.Host != baseUri.Host || uri.Port != baseUri.Port)
        {
            throw new InvalidOperationException("La ruta de la pasarela no pertenece al proveedor configurado.");
        }

        using var solicitud = new HttpRequestMessage(HttpMethod.Delete, uri);
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", opciones.Value.ClavePrivada);
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(opciones.Value.SegundosEspera));
        using var respuesta = await http.SendAsync(solicitud, HttpCompletionOption.ResponseHeadersRead, limite.Token);
        if (respuesta.StatusCode != System.Net.HttpStatusCode.OK)
        {
            throw new HttpRequestException($"La pasarela respondió HTTP {(int)respuesta.StatusCode}.", null, respuesta.StatusCode);
        }
    }

    private async Task<JsonDocument> EnviarAsync(string ruta, object datos, CancellationToken cancellationToken, HttpMethod metodo = null)
    {
        if (!Disponible())
        {
            throw new InvalidOperationException("La integración de tarjetas de prueba no está disponible.");
        }

        var baseUri = new Uri(opciones.Value.UrlBase);
        var uri = new Uri(baseUri, ruta);
        if (uri.Scheme != baseUri.Scheme || uri.Host != baseUri.Host || uri.Port != baseUri.Port)
        {
            throw new InvalidOperationException("La ruta de la pasarela no pertenece al proveedor configurado.");
        }

        using var solicitud = new HttpRequestMessage(metodo ?? HttpMethod.Post, uri);
        if (datos is not null)
        {
            solicitud.Content = JsonContent.Create(datos);
        }
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", opciones.Value.ClavePrivada);
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(opciones.Value.SegundosEspera));
        using var respuesta = await http.SendAsync(solicitud, HttpCompletionOption.ResponseHeadersRead, limite.Token);
        var esperado = metodo == HttpMethod.Get ? System.Net.HttpStatusCode.OK : System.Net.HttpStatusCode.Created;
        if (respuesta.StatusCode != esperado)
        {
            throw new HttpRequestException($"La pasarela respondió HTTP {(int)respuesta.StatusCode}.", null, respuesta.StatusCode);
        }

        await using var flujo = await respuesta.Content.ReadAsStreamAsync(limite.Token);
        using var buffer = new MemoryStream();
        var bloque = new byte[4096];
        int leidos;
        while ((leidos = await flujo.ReadAsync(bloque, limite.Token)) > 0)
        {
            if (buffer.Length + leidos > 65536)
            {
                throw new InvalidOperationException("La respuesta de la pasarela supera el tamaño permitido.");
            }

            await buffer.WriteAsync(bloque.AsMemory(0, leidos), limite.Token);
        }

        try
        {
            return JsonDocument.Parse(buffer.ToArray());
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("La respuesta de la pasarela no es válida.", ex);
        }
    }

    private static bool RutaValida(string ruta)
    {
        return !string.IsNullOrWhiteSpace(ruta) && !Uri.TryCreate(ruta, UriKind.Absolute, out _) && !ruta.Contains('\\') && !ruta.Contains('?') && !ruta.Contains('#');
    }

    private static bool IdValido(string id, string prefijo)
    {
        return id?.StartsWith(prefijo, StringComparison.Ordinal) == true && id.Length > prefijo.Length && id.Length <= 100 && id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
    }

    private static string Campo(JsonElement objeto, string nombre)
    {
        return objeto.ValueKind == JsonValueKind.Object && objeto.TryGetProperty(nombre, out var valor) && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;
    }

    private static JsonElement DatosTarjeta(JsonElement raiz)
    {
        if (raiz.ValueKind == JsonValueKind.Object && raiz.TryGetProperty("source", out var fuente) && fuente.ValueKind == JsonValueKind.Object)
        {
            return fuente;
        }

        if (raiz.ValueKind == JsonValueKind.Object && raiz.TryGetProperty("token", out var token) && token.ValueKind == JsonValueKind.Object)
        {
            return token;
        }

        return default;
    }
}