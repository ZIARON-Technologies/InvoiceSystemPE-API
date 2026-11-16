using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>Perfiles y usuarios de la empresa activa. Todo exige el permiso "seguridad.administrar".</summary>
    [Authorize]
    [Route("api/seguridad")]
    [RequierePermiso(Permisos.SeguridadAdministrar)]
    public class SeguridadController(ISeguridadService seguridad) : ApiController
    {
        /// <summary>Permisos del sistema agrupados por módulo (para armar perfiles).</summary>
        [HttpGet("permisos")]
        [ProducesResponseType<IReadOnlyList<ModuloPermisos>>(StatusCodes.Status200OK)]
        public IActionResult ListarPermisos() => Ok(Permisos.Modulos);

        /// <summary>Lista los perfiles de acceso de la empresa activa.</summary>
        [HttpGet("perfiles")]
        [ProducesResponseType<IReadOnlyList<PerfilDetalle>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> ListarPerfiles(CancellationToken cancellationToken) =>
            Responder(await seguridad.PerfilesAsync(EmpresaActual, cancellationToken), Ok);

        /// <summary>Crea un perfil de acceso con los permisos indicados.</summary>
        [HttpPost("perfiles")]
        [ProducesResponseType<PerfilDetalle>(StatusCodes.Status201Created)]
        public async Task<IActionResult> CrearPerfil(DatosPerfilAcceso datos, CancellationToken cancellationToken) =>
            Responder(await seguridad.CrearPerfilAsync(EmpresaActual, datos, cancellationToken), p => StatusCode(StatusCodes.Status201Created, p));

        /// <summary>Actualiza el nombre, descripción y permisos de un perfil.</summary>
        [HttpPut("perfiles/{idPublico:guid}")]
        [ProducesResponseType<PerfilDetalle>(StatusCodes.Status200OK)]
        public async Task<IActionResult> ActualizarPerfil(Guid idPublico, DatosPerfilAcceso datos, CancellationToken cancellationToken) =>
            Responder(await seguridad.ActualizarPerfilAsync(EmpresaActual, idPublico, datos, cancellationToken), Ok);

        /// <summary>Elimina un perfil que no sea predefinido ni esté asignado a usuarios.</summary>
        [HttpDelete("perfiles/{idPublico:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> EliminarPerfil(Guid idPublico, CancellationToken cancellationToken) =>
            Responder(await seguridad.EliminarPerfilAsync(EmpresaActual, idPublico, cancellationToken), _ => NoContent());

        /// <summary>Lista las personas que tienen acceso a la empresa activa.</summary>
        [HttpGet("usuarios")]
        [ProducesResponseType<IReadOnlyList<UsuarioEmpresa>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> ListarUsuarios(CancellationToken cancellationToken) =>
            Responder(await seguridad.UsuariosAsync(EmpresaActual, UsuarioActual, cancellationToken), Ok);

        /// <summary>
        /// Da acceso a una persona por su correo. Si aún no tiene cuenta, se crea con una contraseña temporal que
        /// viene en la respuesta una sola vez.
        /// </summary>
        [HttpPost("usuarios")]
        [ProducesResponseType<UsuarioAgregado>(StatusCodes.Status201Created)]
        public async Task<IActionResult> AgregarUsuario(DatosNuevoAcceso datos, CancellationToken cancellationToken) =>
            Responder(await seguridad.AgregarUsuarioAsync(EmpresaActual, UsuarioActual, datos, cancellationToken), u => StatusCode(StatusCodes.Status201Created, u));

        /// <summary>Cambia el perfil o estado de acceso de una persona en la empresa.</summary>
        [HttpPut("usuarios/{idPublico:guid}")]
        [ProducesResponseType<UsuarioEmpresa>(StatusCodes.Status200OK)]
        public async Task<IActionResult> ActualizarAcceso(Guid idPublico, DatosAcceso datos, CancellationToken cancellationToken) =>
            Responder(await seguridad.ActualizarAccesoAsync(EmpresaActual, UsuarioActual, idPublico, datos, cancellationToken), Ok);

        /// <summary>Quita el acceso de una persona a la empresa activa sin eliminar su cuenta.</summary>
        [HttpDelete("usuarios/{idPublico:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> QuitarAcceso(Guid idPublico, CancellationToken cancellationToken) =>
            Responder(await seguridad.QuitarAccesoAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken), _ => NoContent());
    }
}