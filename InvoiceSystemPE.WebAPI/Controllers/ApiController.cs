using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>Base de los controladores: traduce <see cref="Resultado{T}"/> a respuestas HTTP con ProblemDetails.</summary>
    [ApiController]
    public abstract class ApiController : ControllerBase
    {
        /// <summary>
        /// IdPublico del usuario de la sesión (los endpoints que lo usan exigen [Authorize]).
        /// </summary>
        protected Guid UsuarioActual
        {
            get
            {
                return User.UsuarioIdPublico() ?? Guid.Empty;
            }
        }

        /// <summary>
        /// Empresa activa de la sesión (los endpoints que la usan llevan [RequierePermiso]).
        /// </summary>
        protected int EmpresaActual
        {
            get
            {
                return HttpContext.RequestServices.GetRequiredService<IEmpresaActual>().EmpresaId ?? 0;
            }
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="resultado">Valor de entrada 'resultado'.</param>
        /// <param name="exito">Valor de entrada 'exito'.</param>
        /// <returns>El resultado de la operación.</returns>
        protected IActionResult Responder<T>(Resultado<T> resultado, Func<T, IActionResult> exito)
        {
            if (resultado.Exito)
            {
                return exito(resultado.Valor!);
            }

            if (resultado.Error == TipoError.Invalido)
            {
                return ValidationProblem(new ValidationProblemDetails(resultado.Errores.ToDictionary(e => e.Key, e => new[] { e.Value }))
                {
                    Title = resultado.Mensaje
                });
            }

            var estado = resultado.Error switch
            {
                TipoError.NoEncontrado => StatusCodes.Status404NotFound,
                TipoError.Conflicto => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status403Forbidden
            };

            return StatusCode(estado, new ProblemDetails { Status = estado, Title = resultado.Mensaje });
        }
    }
}