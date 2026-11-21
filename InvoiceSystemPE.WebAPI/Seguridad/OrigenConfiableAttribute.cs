using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Protección contra CSRF en los endpoints que usan la cookie de sesión (<c>isp_sesion</c>): si el navegador dice que
    /// la petición viene de otro sitio (cabeceras <c>Sec-Fetch-Site</c> u <c>Origin</c>) y ese origen no es la propia API ni
    /// uno de <c>Cors:AllowedOrigins</c>, responde 403 y no ejecuta nada. Complementa a la cookie <c>SameSite=Strict</c>.
    /// Los clientes que no son navegadores (sin esas cabeceras) no se ven afectados.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class OrigenConfiableAttribute : Attribute, IAuthorizationFilter
    {
        /// <summary>Código del error para el frontend.</summary>
        public const string Codigo = "origen-no-permitido";

        /// <inheritdoc />
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var request = context.HttpContext.Request;
            var origenesPermitidos = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>()
                .GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            if (EsConfiable(request, origenesPermitidos))
            {
                return;
            }

            var problema = new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "La solicitud no viene de la aplicación. Abre la aplicación desde su dirección y vuelve a intentarlo."
            };
            problema.Extensions["codigo"] = Codigo;
            context.Result = new ObjectResult(problema) { StatusCode = StatusCodes.Status403Forbidden };
        }

        /// <summary>
        /// Decide si la petición viene de la propia aplicación (o de un cliente que no es un navegador).
        /// </summary>
        /// <param name="request">Petición HTTP.</param>
        /// <param name="origenesPermitidos">Orígenes de <c>Cors:AllowedOrigins</c>.</param>
        /// <returns><c>true</c> si se puede atender.</returns>
        public static bool EsConfiable(HttpRequest request, IReadOnlyCollection<string> origenesPermitidos)
        {
            var sitio = request.Headers["Sec-Fetch-Site"].ToString();
            if (sitio is "same-origin" or "none")
            {
                return true;
            }

            var origen = request.Headers.Origin.ToString();
            if (!string.IsNullOrEmpty(origen))
            {
                var propio = $"{request.Scheme}://{request.Host.Value}";
                return string.Equals(origen, propio, StringComparison.OrdinalIgnoreCase)
                    || origenesPermitidos.Any(o => string.Equals(o.TrimEnd('/'), origen, StringComparison.OrdinalIgnoreCase));
            }

            // Sin Origin: un navegador que avisa que viene de otro sitio no se atiende; un cliente sin navegador, sí.
            return sitio is not ("cross-site" or "same-site");
        }
    }
}