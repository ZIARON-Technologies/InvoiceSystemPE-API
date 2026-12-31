using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.MyProfile;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Datos de la persona que usa el sistema. El cambio de contraseña está en /api/auth/cambiar-clave.
/// </summary>
[Authorize]
[Route("api/my-profile")]
public class MyProfileController(IMyProfileService myProfile) : ApiController
{
    /// <summary>
    /// Obtiene el perfil de la persona autenticada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<UserProfile>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var operationResponse = await myProfile.GetAsync(CurrentUser, cancellationToken);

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
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut]
    [ProducesResponseType<ApiResponse<UserProfile>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(ProfileData data, CancellationToken cancellationToken)
    {
        var operationResponse = await myProfile.UpdateAsync(CurrentUser, data, cancellationToken);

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