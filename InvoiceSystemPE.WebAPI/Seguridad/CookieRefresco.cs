namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Cookie con el token de refresco: HttpOnly (JavaScript no la puede leer), Secure y SameSite=Strict, y solo
    /// viaja a las rutas de autenticación. El frontend llama a la API desde el mismo origen (proxy en desarrollo,
    /// mismo dominio en producción).
    /// </summary>
    public static class CookieRefresco
    {

        /// <summary>
        /// Define el valor constante Nombre.
        /// </summary>
        public const string Nombre = "isp_sesion";

        /// <summary>
        /// Define el valor constante Ruta.
        /// </summary>
        public const string Ruta = "/api/auth";

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="request">Datos enviados en la solicitud.</param>
        /// <returns>El resultado de la operación.</returns>
        public static string Leer(HttpRequest request)
        {
            return request.Cookies[Nombre];
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="response">Valor de entrada 'response'.</param>
        /// <param name="token">Valor de entrada 'token'.</param>
        /// <param name="expira">Valor de entrada 'expira'.</param>
        public static void Escribir(HttpResponse response, string token, DateTime expira)
        {
            response.Cookies.Append(Nombre, token, Opciones(expira));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="response">Valor de entrada 'response'.</param>
        public static void Borrar(HttpResponse response)
        {
            response.Cookies.Delete(Nombre, Opciones(null));
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="expira">Valor de entrada 'expira'.</param>
        /// <returns>El resultado de la operación.</returns>
        private static CookieOptions Opciones(DateTime? expira)
        {
            return new()
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = Ruta,
                IsEssential = true,
                Expires = expira is null ? null : new DateTimeOffset(expira.Value, TimeSpan.Zero)
            }
            ;
        }
    }
}