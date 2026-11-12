using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Exige sesión, una empresa activa y el permiso indicado en ella (claims <c>permiso</c> del token).
    /// Sin permiso responde 403 con un mensaje claro.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class RequierePermisoAttribute(string permiso) : Attribute, IAuthorizationFilter
    {
        public string Permiso { get; } = permiso;

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var usuario = context.HttpContext.User;
            if (usuario.Identity?.IsAuthenticated != true)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var empresa = context.HttpContext.RequestServices.GetRequiredService<IEmpresaActual>();
            if (empresa.EmpresaId is null)
            {
                context.Result = Prohibido("Primero elige o registra una empresa.");
                return;
            }

            if (!usuario.TienePermiso(Permiso))
            {
                context.Result = Prohibido("Tu perfil no tiene permiso para hacer esto. Pídeselo al administrador de la empresa.");
            }
        }

        private static ObjectResult Prohibido(string titulo) =>
            new(new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = titulo }) { StatusCode = StatusCodes.Status403Forbidden };
    }
}