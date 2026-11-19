using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>
    /// Perfiles y usuarios de la empresa activa. Todo exige el permiso "seguridad.administrar".
    /// </summary>
    [Authorize]
    [Route("api/seguridad")]
    [RequierePermiso(Permisos.SeguridadAdministrar)]
    public class SeguridadController(ISeguridadService seguridad) : ApiController
    {
        /// <summary>
        /// Permisos del sistema agrupados por módulo (para armar perfiles).
        /// </summary>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("permisos")]
        [ProducesResponseType<IReadOnlyList<ModuloPermisos>>(StatusCodes.Status200OK)]
        public IActionResult ListarPermisos()
        {
            return Ok(Permisos.Modulos);
        }

        /// <summary>
        /// Lista los perfiles de acceso de la empresa activa.
        /// </summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("perfiles")]
        [ProducesResponseType<IReadOnlyList<PerfilDetalle>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> ListarPerfiles(CancellationToken cancellationToken)
        {
            return Responder(await seguridad.PerfilesAsync(EmpresaActual, cancellationToken), Ok);
        }

        /// <summary>
        /// Crea un perfil de acceso con los permisos indicados.
        /// </summary>
        /// <param name="datos">Datos que se procesarán en la operación.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPost("perfiles")]
        [RequiereReautenticacion]
        [ProducesResponseType<PerfilDetalle>(StatusCodes.Status201Created)]
        public async Task<IActionResult> CrearPerfil(DatosPerfilAcceso datos, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.CrearPerfilAsync(EmpresaActual, datos, cancellationToken), p => StatusCode(StatusCodes.Status201Created, p));
        }

        /// <summary>
        /// Actualiza el nombre, descripción y permisos de un perfil.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="datos">Datos que se procesarán en la operación.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPut("perfiles/{idPublico:guid}")]
        [RequiereReautenticacion]
        [ProducesResponseType<PerfilDetalle>(StatusCodes.Status200OK)]
        public async Task<IActionResult> ActualizarPerfil(Guid idPublico, DatosPerfilAcceso datos, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.ActualizarPerfilAsync(EmpresaActual, idPublico, datos, cancellationToken), Ok);
        }

        /// <summary>
        /// Elimina un perfil que no sea predefinido ni esté asignado a usuarios.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpDelete("perfiles/{idPublico:guid}")]
        [RequiereReautenticacion]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> EliminarPerfil(Guid idPublico, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.EliminarPerfilAsync(EmpresaActual, idPublico, cancellationToken), _ => NoContent());
        }

        /// <summary>
        /// Lista las personas que tienen acceso a la empresa activa.
        /// </summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("usuarios")]
        [ProducesResponseType<IReadOnlyList<UsuarioEmpresa>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> ListarUsuarios(CancellationToken cancellationToken)
        {
            return Responder(await seguridad.UsuariosAsync(EmpresaActual, UsuarioActual, cancellationToken), Ok);
        }

        /// <summary>
        /// Da acceso a una persona por su correo. Si aún no tiene cuenta, se crea con una contraseña temporal que
        /// viene en la respuesta una sola vez.
        /// </summary>
        /// <param name="datos">Datos que se procesarán en la operación.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPost("usuarios")]
        [NoDisponibleEnDemo]
        [RequiereReautenticacion]
        [ProducesResponseType<UsuarioAgregado>(StatusCodes.Status201Created)]
        public async Task<IActionResult> AgregarUsuario(DatosNuevoAcceso datos, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.AgregarUsuarioAsync(EmpresaActual, UsuarioActual, datos, cancellationToken), u => StatusCode(StatusCodes.Status201Created, u));
        }

        /// <summary>
        /// Cambia el perfil o estado de acceso de una persona en la empresa.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="datos">Datos que se procesarán en la operación.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPut("usuarios/{idPublico:guid}")]
        [RequiereReautenticacion]
        [ProducesResponseType<UsuarioEmpresa>(StatusCodes.Status200OK)]
        public async Task<IActionResult> ActualizarAcceso(Guid idPublico, DatosAcceso datos, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.ActualizarAccesoAsync(EmpresaActual, UsuarioActual, idPublico, datos, cancellationToken), Ok);
        }

        /// <summary>
        /// Quita el acceso de una persona a la empresa activa sin eliminar su cuenta (baja lógica): deja de ver la
        /// empresa en su selector, panel y reportes en menos de un minuto, y se conserva el historial. Volver a darle
        /// acceso reactiva el mismo registro.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpDelete("usuarios/{idPublico:guid}")]
        [RequiereReautenticacion]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> QuitarAcceso(Guid idPublico, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.QuitarAccesoAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken), _ => NoContent());
        }

        /// <summary>
        /// Restablece el acceso de una persona (perdió su contraseña temporal, su contraseña o su teléfono): genera una
        /// contraseña temporal nueva que se muestra una sola vez, desactiva su verificación en dos pasos y cierra sus
        /// sesiones. Solo para personas cuya cuenta administra esta cuenta; nunca la propia.
        /// </summary>
        /// <param name="idPublico">Persona a restablecer.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>La contraseña temporal nueva.</returns>
        [HttpPost("usuarios/{idPublico:guid}/restablecer-acceso")]
        [NoDisponibleEnDemo]
        [RequiereReautenticacion]
        [ProducesResponseType<AccesoRestablecido>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> RestablecerAcceso(Guid idPublico, CancellationToken cancellationToken)
        {
            return Responder(await seguridad.RestablecerAccesoAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken), Ok);
        }
    }
}