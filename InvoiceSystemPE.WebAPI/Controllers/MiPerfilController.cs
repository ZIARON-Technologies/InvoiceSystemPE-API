using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.MiPerfil;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Datos de la persona que usa el sistema. El cambio de contraseña está en /api/auth/cambiar-clave.
/// </summary>
[Authorize]
[Route("api/perfil")]
public class MiPerfilController(IMiPerfilService perfil) : ApiController
{
    /// <summary>
    /// Obtiene el perfil de la persona autenticada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<PerfilUsuario>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(CancellationToken cancellationToken)
    {
        var operationResponse = await perfil.ObtenerAsync(UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Actualiza nombres, apellido paterno y materno, y teléfono del perfil de la persona autenticada.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut]
    [ProducesResponseType<ApiResponse<PerfilUsuario>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Actualizar(DatosPerfil datos, CancellationToken cancellationToken)
    {
        var operationResponse = await perfil.ActualizarAsync(UsuarioActual, datos, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }
}