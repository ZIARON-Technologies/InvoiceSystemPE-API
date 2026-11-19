using System.Globalization;

using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Acción crítica (credenciales SUNAT, accesos de usuarios, perfiles, API keys): exige que el usuario haya vuelto a
    /// confirmar su contraseña hace pocos minutos (<see cref="OpcionesSeguridadCuenta.MinutosReautenticacion"/>). Si no,
    /// responde 403 con el código <see cref="Codigo"/> y no ejecuta nada; el frontend pide la contraseña, llama a
    /// <c>POST api/perfil/seguridad/reautenticar</c> y repite la acción con el token nuevo.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class RequiereReautenticacionAttribute : Attribute, IAsyncAuthorizationFilter
    {
        /// <summary>Código del error para el frontend.</summary>
        public const string Codigo = "reautenticacion-requerida";

        /// <inheritdoc />
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var http = context.HttpContext;
            if (http.User.Identity?.IsAuthenticated != true || context.Result is not null)
            {
                return;
            }

            var opciones = http.RequestServices.GetRequiredService<OpcionesSeguridadCuenta>();
            var ahora = http.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
            var reciente = long.TryParse(http.User.FindFirst(ClaimsSesion.Reautenticado)?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var segundos)
                && DateTimeOffset.FromUnixTimeSeconds(segundos) is var momento
                && momento <= ahora.AddMinutes(1)
                && ahora - momento <= TimeSpan.FromMinutes(opciones.MinutosReautenticacion);
            if (reciente)
            {
                return;
            }

            var usuarioId = http.User.UsuarioIdPublico();
            var usuario = usuarioId is { } id
                ? await http.RequestServices.GetRequiredService<IRepositorioUsuarios>().ObtenerPorIdPublicoAsync(id, http.RequestAborted)
                : null;
            var problema = new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Por seguridad, confirma tu contraseña para continuar."
            };
            problema.Extensions["codigo"] = Codigo;
            problema.Extensions["requiereCodigo"] = usuario?.MfaHabilitado == true;
            context.Result = new ObjectResult(problema) { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}