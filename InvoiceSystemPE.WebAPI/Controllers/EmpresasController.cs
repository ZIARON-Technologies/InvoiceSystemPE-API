using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>
    /// Empresas con las que trabaja el usuario, registro de empresas y datos de la empresa activa.
    /// </summary>
    [Authorize]
    [Route("api/empresas")]
    public class EmpresasController(IAutenticacionService autenticacion, IEmpresasService empresas) : ApiController
    {
        public sealed record EmpresaResponse(Guid IdPublico, string Ruc, string RazonSocial, string Perfil);

        public sealed record PaginaResponse(IReadOnlyList<EmpresaResponse> Items, int Total);

        [HttpGet("consultar-ruc")]
        public async Task<IActionResult> ConsultarRuc([FromQuery] string ruc, CancellationToken cancellationToken)
        {
            return Responder(await empresas.ConsultarRucAsync(ruc, cancellationToken), Ok);
        }

        /// <summary>
        /// Empresas del usuario ("Elige tu empresa"), las usadas más recientemente primero. Con
        /// <paramref name="buscar"/>, solo las que coinciden por RUC o razón social (sin distinguir tildes ni
        /// mayúsculas). Paginado: <paramref name="top"/> por página; <c>Total</c> cuenta todas las que coinciden.
        /// </summary>
        /// <param name="buscar">Parte del RUC o de la razón social.</param>
        /// <param name="top">Empresas por página (1 a 50).</param>
        /// <param name="pagina">Página, desde 1.</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet]
        [ProducesResponseType<PaginaResponse>(StatusCodes.Status200OK)]
        public async Task<IActionResult> Buscar([FromQuery] string buscar, [FromQuery] int top = 10, [FromQuery] int pagina = 1, CancellationToken cancellationToken = default)
        {
            var resultado = await autenticacion.BuscarEmpresasAsync(UsuarioActual, buscar, top, pagina, cancellationToken);

            return Ok(new PaginaResponse(
                resultado.Items.Select(e => new EmpresaResponse(e.IdPublico, e.Ruc, e.RazonSocial, e.Perfil)).ToList(),
                resultado.Total));
        }

        /// <summary>
        /// Registra una empresa en la cuenta del usuario, que queda como su administrador.
        /// </summary>
        /// <param name="datos">Datos que se procesarán en la operación.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPost]
        [ProducesResponseType<EmpresaDetalle>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Registrar(DatosEmpresa datos, CancellationToken cancellationToken)
        {
            return Responder(await empresas.RegistrarAsync(UsuarioActual, datos, cancellationToken), e => StatusCode(StatusCodes.Status201Created, e));
        }

        /// <summary>
        /// Datos de la empresa activa (cualquier usuario con acceso a ella).
        /// </summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("actual")]
        [ProducesResponseType<EmpresaDetalle>(StatusCodes.Status200OK)]
        public async Task<IActionResult> ObtenerActual(CancellationToken cancellationToken)
        {
            return EmpresaActual == 0
                ? StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Status = 403, Title = "Primero elige o registra una empresa." })
                : Responder(await empresas.ObtenerAsync(EmpresaActual, cancellationToken), Ok);
        }

        /// <summary>
        /// Actualiza los datos de la empresa activa (el RUC no cambia).
        /// </summary>
        /// <param name="datos">Datos que se procesarán en la operación.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPut("actual")]
        [RequierePermiso(Permisos.EmpresaEditar)]
        [ProducesResponseType<EmpresaDetalle>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ActualizarActual(DatosEmpresa datos, CancellationToken cancellationToken)
        {
            return Responder(await empresas.ActualizarAsync(EmpresaActual, datos, cancellationToken), Ok);
        }

        /// <summary>Da de baja el acceso de la persona autenticada a la empresa activa sin borrar su historial.</summary>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>Sin contenido cuando el acceso se dio de baja.</returns>
        [HttpPost("actual/salir")]
        [RequiereReautenticacion]
        public async Task<IActionResult> Salir(CancellationToken cancellationToken)
        {
            return Responder(await empresas.SalirAsync(EmpresaActual, UsuarioActual, cancellationToken), _ => NoContent());
        }

        /// <summary>Desactiva globalmente la empresa activa. La información se conserva para auditoría.</summary>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>Sin contenido cuando la empresa queda desactivada.</returns>
        [HttpPost("actual/desactivar")]
        [RequierePermiso(Permisos.EmpresaEditar)]
        [RequiereReautenticacion]
        public async Task<IActionResult> Desactivar(CancellationToken cancellationToken)
        {
            return Responder(await empresas.DesactivarAsync(EmpresaActual, UsuarioActual, cancellationToken), _ => NoContent());
        }
    }
}