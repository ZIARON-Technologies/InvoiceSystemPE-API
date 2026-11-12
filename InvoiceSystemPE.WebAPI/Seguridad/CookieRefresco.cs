namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Cookie con el token de refresco: HttpOnly (JavaScript no la puede leer), Secure y SameSite=Strict, y solo
    /// viaja a las rutas de autenticación. El frontend llama a la API desde el mismo origen (proxy en desarrollo,
    /// mismo dominio en producción).
    /// </summary>
    public static class CookieRefresco
    {
        public const string Nombre = "isp_sesion";
        public const string Ruta = "/api/auth";

        public static string? Leer(HttpRequest request) => request.Cookies[Nombre];

        public static void Escribir(HttpResponse response, string token, DateTime expira) =>
            response.Cookies.Append(Nombre, token, Opciones(expira));

        public static void Borrar(HttpResponse response) =>
            response.Cookies.Delete(Nombre, Opciones(null));

        private static CookieOptions Opciones(DateTime? expira) => new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = Ruta,
            IsEssential = true,
            Expires = expira is null ? null : new DateTimeOffset(expira.Value, TimeSpan.Zero)
        };
    }
}