using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Acción que la demo sin registro no permite (API keys, credenciales de producción, invitar usuarios, enviar
    /// correos, registrar empresas): un visitante de la demo recibe 403 con el código <see cref="Codigo"/> y no se
    /// ejecuta nada. Las cuentas reales no se ven afectadas.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class NoDisponibleEnDemoAttribute : Attribute, IAsyncAuthorizationFilter
    {
        /// <summary>Código del error para el frontend.</summary>
        public const string Codigo = "no-disponible-en-demo";

        /// <inheritdoc />
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var http = context.HttpContext;
            if (context.Result is not null || http.User.UsuarioIdPublico() is not { } usuario)
            {
                return;
            }

            if (await http.RequestServices.GetRequiredService<IRepositorioDemo>().EsUsuarioDemoAsync(usuario, http.RequestAborted))
            {
                var problema = new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Title = "Esto no está disponible en la demo. Crea tu cuenta gratis para usarlo."
                };
                problema.Extensions["codigo"] = Codigo;
                context.Result = new ObjectResult(problema) { StatusCode = StatusCodes.Status403Forbidden };
            }
        }
    }
}