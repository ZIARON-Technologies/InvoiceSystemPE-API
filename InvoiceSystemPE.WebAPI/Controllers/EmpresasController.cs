using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Empresas con las que trabaja el usuario, registro de empresas y datos de la empresa activa.
/// </summary>
[Authorize]
[Route("api/empresas")]
public class EmpresasController(IAutenticacionService autenticacion, IEmpresasService empresas, ILogoEmpresaService logos) : ApiController
{
    [HttpGet("consultar-ruc")]
    [ProducesResponseType<ApiResponse<ConsultaRucEmpresa>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarRuc([FromQuery] string ruc, CancellationToken cancellationToken)
    {
        var operationResponse = await empresas.ConsultarRucAsync(ruc, cancellationToken);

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
    [ProducesResponseType<ApiResponse<PaginaEmpresasResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Buscar([FromQuery] string buscar, [FromQuery] int top = 10, [FromQuery] int pagina = 1, CancellationToken cancellationToken = default)
    {
        var resultado = await autenticacion.BuscarEmpresasAsync(UsuarioActual, buscar, top, pagina, cancellationToken);

        if (resultado.Status)
        {
            return Ok(resultado);
        }
        else
        {
            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }

    /// <summary>
    /// Registra una empresa en la cuenta del usuario, que queda como su administrador.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [ProducesResponseType<ApiResponse<EmpresaDetalle>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(DatosEmpresa datos, CancellationToken cancellationToken)
    {
        var operationResponse = await empresas.RegistrarAsync(UsuarioActual, datos, cancellationToken);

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
    /// Datos de la empresa activa (cualquier usuario con acceso a ella).
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("actual")]
    [ProducesResponseType<ApiResponse<EmpresaDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerActual(CancellationToken cancellationToken)
    {
        var operationResponse = await empresas.ObtenerAsync(EmpresaActual, cancellationToken);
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
    /// Actualiza los datos de la empresa activa (el RUC no cambia).
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("actual")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<EmpresaDetalle>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ActualizarActual(DatosEmpresa datos, CancellationToken cancellationToken)
    {
        var operationResponse = await empresas.ActualizarAsync(EmpresaActual, datos, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Logo de la empresa activa (PNG o JPG en Base64); contenido vacío si no tiene.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El logo.</returns>
    [HttpGet("actual/logo")]
    [ProducesResponseType<ApiResponse<LogoEmpresa>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerLogo(CancellationToken cancellationToken)
    {
        var operationResponse = await logos.ObtenerAsync(EmpresaActual, cancellationToken);
        return operationResponse.Status ? Ok(operationResponse) : StatusCode(operationResponse.HttpStatusCode, operationResponse);
    }

    /// <summary>Guarda o reemplaza el logo (PNG o JPG de hasta 500 KB): sale en el PDF A4 y en el ticket.</summary>
    /// <param name="logo">Imagen en Base64.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El logo guardado.</returns>
    [HttpPut("actual/logo")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequestSizeLimit(1024 * 1024)]
    [ProducesResponseType<ApiResponse<LogoEmpresa>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GuardarLogo(LogoEmpresa logo, CancellationToken cancellationToken)
    {
        var operationResponse = await logos.GuardarAsync(EmpresaActual, logo, cancellationToken);
        return operationResponse.Status ? Ok(operationResponse) : StatusCode(operationResponse.HttpStatusCode, operationResponse);
    }

    /// <summary>Quita el logo de la empresa activa.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><c>true</c> al quitarlo.</returns>
    [HttpDelete("actual/logo")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> QuitarLogo(CancellationToken cancellationToken)
    {
        var operationResponse = await logos.QuitarAsync(EmpresaActual, cancellationToken);
        return operationResponse.Status ? Ok(operationResponse) : StatusCode(operationResponse.HttpStatusCode, operationResponse);
    }

    /// <summary>Da de baja el acceso de la persona autenticada a la empresa activa sin borrar su historial.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Sin contenido cuando el acceso se dio de baja.</returns>
    [HttpPost("actual/salir")]
    [RequiereReautenticacion]
    public async Task<IActionResult> Salir(CancellationToken cancellationToken)
    {
        var operationResponse = await empresas.SalirAsync(EmpresaActual, UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Desactiva la empresa y revoca sus API keys. La información se conserva para auditoría.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Sin contenido cuando la empresa queda desactivada.</returns>
    [HttpPost("actual/desactivar")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    public async Task<IActionResult> Desactivar(CancellationToken cancellationToken)
    {
        var operationResponse = await empresas.DesactivarAsync(EmpresaActual, UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }
}