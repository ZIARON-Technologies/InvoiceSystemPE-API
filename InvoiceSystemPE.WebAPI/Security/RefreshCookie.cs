namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>
/// Cookie con el token de refresco: HttpOnly (JavaScript no la puede leer), Secure y SameSite=Strict, y solo
/// viaja a las rutas de autenticación. El frontend llama a la API desde el mismo origen (proxy en desarrollo,
/// mismo dominio en producción).
/// </summary>
public static class RefreshCookie
{

    /// <summary>
    /// Define el valor constante Nombre.
    /// </summary>
    public const string Name = "isp_session";

    /// <summary>
    /// Define el valor constante Ruta.
    /// </summary>
    public const string Path = "/api/auth";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Read(HttpRequest request)
    {
        return request.Cookies[Name];
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="response">Valor de entrada 'response'.</param>
    /// <param name="token">Valor de entrada 'token'.</param>
    /// <param name="expires">Valor de entrada 'expires'.</param>
    public static void Write(HttpResponse response, string token, DateTime expires)
    {
        response.Cookies.Append(Name, token, Options(expires));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="response">Valor de entrada 'response'.</param>
    public static void Delete(HttpResponse response)
    {
        response.Cookies.Delete(Name, Options(null));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="expires">Valor de entrada 'expires'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static CookieOptions Options(DateTime? expires)
    {
        return new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = Path,
            IsEssential = true,
            Expires = expires is null ? null : new DateTimeOffset(expires.Value, TimeSpan.Zero)
        }
        ;
    }
}