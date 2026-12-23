using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Perfiles y usuarios de la empresa activa. Cada acción exige el permiso "seguridad.administrar".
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
    [ProducesResponseType<ApiResponse<IReadOnlyList<ModuloPermisos>>>(StatusCodes.Status200OK)]
    public IActionResult ListarPermisos()
    {
        var response = seguridad.ListarPermisos();

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Lista los perfiles de acceso de la empresa activa.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("perfiles")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PerfilDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarPerfiles(CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.PerfilesAsync(EmpresaActual, cancellationToken);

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
    /// Crea un perfil de acceso con los permisos indicados.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost("perfiles")]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<PerfilDetalle>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearPerfil(DatosPerfilAcceso datos, CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.CrearPerfilAsync(EmpresaActual, UsuarioActual, datos, cancellationToken);

        if (operationResponse.Status)
        {
            return StatusCode(StatusCodes.Status201Created, operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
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
    [ProducesResponseType<ApiResponse<PerfilDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarPerfil(Guid idPublico, DatosPerfilAcceso datos, CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.ActualizarPerfilAsync(EmpresaActual, UsuarioActual, idPublico, datos, cancellationToken);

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
        var operationResponse = await seguridad.EliminarPerfilAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Lista las personas que tienen acceso a la empresa activa.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("usuarios")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<UsuarioEmpresa>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarUsuarios(CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.UsuariosAsync(EmpresaActual, UsuarioActual, cancellationToken);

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
    /// Da acceso a una persona por su correo. Si aún no tiene cuenta, se crea con una contraseña temporal que
    /// viene en la respuesta una sola vez.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost("usuarios")]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<UsuarioAgregado>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AgregarUsuario(DatosNuevoAcceso datos, CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.AgregarUsuarioAsync(EmpresaActual, UsuarioActual, datos, cancellationToken);

        if (operationResponse.Status)
        {
            return StatusCode(StatusCodes.Status201Created, operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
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
    [ProducesResponseType<ApiResponse<UsuarioEmpresa>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarAcceso(Guid idPublico, DatosAcceso datos, CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.ActualizarAccesoAsync(EmpresaActual, UsuarioActual, idPublico, datos, cancellationToken);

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
        var operationResponse = await seguridad.QuitarAccesoAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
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
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<AccesoRestablecido>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RestablecerAcceso(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await seguridad.RestablecerAccesoAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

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