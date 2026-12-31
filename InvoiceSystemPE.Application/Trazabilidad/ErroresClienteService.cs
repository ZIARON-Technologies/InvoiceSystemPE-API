using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Observabilidad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Application.Trazabilidad;

/// <summary>Error que reporta el navegador. Nada de esto identifica al usuario: eso sale del token, si lo hay.</summary>
/// <param name="Tipo">Clase de error: error, promesa o http.</param>
/// <param name="Mensaje">Mensaje del error (hasta 500 caracteres).</param>
/// <param name="Ruta">Pantalla donde ocurrió (sin parámetros ni fragmento).</param>
/// <param name="Pila">Pila del error (hasta 4000 caracteres).</param>
/// <param name="Version">Versión del frontend.</param>
/// <param name="Correlacion">Código de seguimiento de la respuesta de la API relacionada, si lo hubo.</param>
public sealed record ErrorCliente(string Tipo, string Mensaje, string Ruta, string Pila, string Version, string Correlacion);

/// <summary>Recepción de errores del navegador: valida, depura y encola sin bloquear.</summary>
public interface IErroresClienteService
{
    /// <summary>Valida y encola el error.</summary>
    /// <param name="error">Error reportado.</param>
    /// <param name="usuarioIdPublico">Usuario del token (no del cuerpo), o null.</param>
    /// <param name="empresaIdPublico">Empresa activa del token, o null.</param>
    /// <returns>Verdadero si se aceptó; un error de validación si no.</returns>
    ApiResponse<object> Recibir(ErrorCliente error, Guid? usuarioIdPublico, Guid? empresaIdPublico);
}

/// <inheritdoc />
public sealed partial class ErroresClienteService(IRegistroEventosTecnicos eventos, TimeProvider reloj) : IErroresClienteService
{
    /// <summary>Clases de error admitidas.</summary>
    public static readonly IReadOnlyList<string> Tipos = ["error", "promesa", "http"];

    /// <inheritdoc />
    public ApiResponse<object> Recibir(ErrorCliente error, Guid? usuarioIdPublico, Guid? empresaIdPublico)
    {
        var tipo = error?.Tipo?.Trim();
        var mensaje = Depurar(error?.Mensaje, 500);
        if (tipo is null || !Tipos.Contains(tipo) || string.IsNullOrEmpty(mensaje))
        {
            return ApiResponse<object>.Invalid("error", AppResponseMessages.BusinessErrors.Validation138, AppResponseCodes.Messages.BusinessErrors.Validation138);
        }

        var correlacion = error.Correlacion?.Trim();
        if (correlacion is { Length: > 64 } || correlacion?.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or ':' or '.' or '|')) == true)
        {
            correlacion = null;
        }

        var version = Depurar(error.Version, 30);
        eventos.Registrar(new EventoTecnico
        {
            Fecha = reloj.GetUtcNow().UtcDateTime,
            Origen = EventosTecnicos.OrigenNavegador,
            Tipo = EventosTecnicos.ErrorCliente,
            Ruta = RutaSinParametros(error.Ruta),
            Metodo = tipo,
            Mensaje = mensaje,
            Detalle = Depurar(error.Pila, 4000) is { } pila && version is not null ? $"v{version}\n{pila}" : Depurar(error.Pila, 4000),
            Correlacion = correlacion,
            UsuarioIdPublico = usuarioIdPublico,
            EmpresaIdPublico = empresaIdPublico
        });

        // Aunque la cola esté llena, el navegador no tiene nada que hacer: se responde igual.
        return ApiResponse<object>.Ok(null, AppResponseMessages.EndpointOperations.TelemetryReceived, AppResponseCodes.Messages.EndpointOperations.TelemetryReceived);
    }

    /// <summary>
    /// Ruta de la pantalla sin consulta ni fragmento (pueden llevar tokens de enlaces) y acotada.
    /// </summary>
    /// <param name="ruta">Ruta reportada.</param>
    /// <returns>La ruta depurada, o null.</returns>
    public static string RutaSinParametros(string ruta)
    {
        if (string.IsNullOrWhiteSpace(ruta))
        {
            return null;
        }

        var limpia = ruta.Trim();
        var corte = limpia.IndexOfAny(['?', '#']);
        if (corte >= 0)
        {
            limpia = limpia[..corte];
        }

        return Depurar(limpia, 200);
    }

    /// <summary>
    /// Quita caracteres de control, oculta lo que parezca un secreto (tokens, correos, números largos como los de una
    /// tarjeta) y recorta el texto.
    /// </summary>
    /// <param name="texto">Texto recibido.</param>
    /// <param name="maximo">Largo máximo.</param>
    /// <returns>El texto depurado, o null si queda vacío.</returns>
    public static string Depurar(string texto, int maximo)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        var limpio = new string([.. texto.Where(c => c is '\n' || !char.IsControl(c))]).Trim();
        limpio = Jwt().Replace(limpio, "[token]");
        limpio = Bearer().Replace(limpio, "Bearer [token]");
        limpio = Correo().Replace(limpio, "[correo]");
        limpio = NumeroLargo().Replace(limpio, "[número]");
        limpio = ClaveLarga().Replace(limpio, "[valor]");
        if (limpio.Length > maximo)
        {
            limpio = limpio[..maximo];
        }

        return limpio.Length == 0 ? null : limpio;
    }

    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]*")]
    private static partial Regex Jwt();

    [GeneratedRegex(@"Bearer\s+\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Bearer();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex Correo();

    [GeneratedRegex(@"\d[\d -]{10,}\d")]
    private static partial Regex NumeroLargo();

    [GeneratedRegex(@"[A-Za-z0-9+/_=-]{40,}")]
    private static partial Regex ClaveLarga();
}