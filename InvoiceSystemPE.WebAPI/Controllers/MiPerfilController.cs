using InvoiceSystemPE.Application.MiPerfil;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>Datos de la persona que usa el sistema. El cambio de contraseña está en /api/auth/cambiar-clave.</summary>
    [Authorize]
    [Route("api/perfil")]
    public class MiPerfilController(IMiPerfilService perfil) : ApiController
    {
        /// <summary>Obtiene el perfil de la persona autenticada.</summary>
        [HttpGet]
        [ProducesResponseType<PerfilUsuario>(StatusCodes.Status200OK)]
        public async Task<IActionResult> Obtener(CancellationToken cancellationToken) =>
            Responder(await perfil.ObtenerAsync(UsuarioActual, cancellationToken), Ok);

        /// <summary>Actualiza nombres, apellidos y teléfono del perfil de la persona autenticada.</summary>
        [HttpPut]
        [ProducesResponseType<PerfilUsuario>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Actualizar(DatosPerfil datos, CancellationToken cancellationToken) =>
            Responder(await perfil.ActualizarAsync(UsuarioActual, datos, cancellationToken), Ok);
    }
}