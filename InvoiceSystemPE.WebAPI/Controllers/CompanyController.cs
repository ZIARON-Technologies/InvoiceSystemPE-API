using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Companies;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Empresas con las que trabaja el usuario, registro de empresas y datos de la empresa activa.
/// </summary>
[Authorize]
[Route("api/companies")]
public class CompanyController(IAuthenticationService authentication, ICompanyService companies, ILogoCompanyService logos) : ApiController
{
    /// <summary>Consulta un RUC en el padrón de SUNAT para autocompletar el registro de la empresa.</summary>
    /// <param name="ruc">RUC de 11 dígitos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los datos del RUC.</returns>
    [HttpGet("query-ruc")]
    [ProducesResponseType<ApiResponse<CompanyRucQuery>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> QueryRuc([FromQuery] string ruc, CancellationToken cancellationToken)
    {
        var operationResponse = await companies.QueryRucAsync(ruc, cancellationToken);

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
    /// <paramref name="search"/>, solo las que coinciden por RUC o razón social (sin distinguir tildes ni
    /// mayúsculas). Paginado: <paramref name="top"/> por página; <c>Total</c> cuenta todas las que coinciden.
    /// </summary>
    /// <param name="search">Parte del RUC o de la razón social.</param>
    /// <param name="top">Empresas por página (1 a 50).</param>
    /// <param name="page">Página, desde 1.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<CompanyPageResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] string search, [FromQuery] int top = 10, [FromQuery] int page = 1, CancellationToken cancellationToken = default)
    {
        var result = await authentication.SearchCompaniesAsync(CurrentUser, search, top, page, cancellationToken);

        if (result.Status)
        {
            return Ok(result);
        }
        else
        {
            return StatusCode(result.HttpStatusCode, result);
        }
    }

    /// <summary>
    /// Registra una empresa en la cuenta del usuario, que queda como su administrador.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [ProducesResponseType<ApiResponse<CompanyDetail>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(CompanyData data, CancellationToken cancellationToken)
    {
        var operationResponse = await companies.RegisterAsync(CurrentUser, data, cancellationToken);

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
    [HttpGet("current")]
    [ProducesResponseType<ApiResponse<CompanyDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        var operationResponse = await companies.GetAsync(CurrentCompany, cancellationToken);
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
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("current")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<CompanyDetail>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateCurrent(CompanyData data, CancellationToken cancellationToken)
    {
        var operationResponse = await companies.UpdateAsync(CurrentCompany, data, cancellationToken);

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
    [HttpGet("current/logo")]
    [ProducesResponseType<ApiResponse<CompanyLogo>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLogo(CancellationToken cancellationToken)
    {
        var operationResponse = await logos.GetAsync(CurrentCompany, cancellationToken);
        return operationResponse.Status ? Ok(operationResponse) : StatusCode(operationResponse.HttpStatusCode, operationResponse);
    }

    /// <summary>Guarda o reemplaza el logo (PNG o JPG de hasta 500 KB): sale en el PDF A4 y en el ticket.</summary>
    /// <param name="logo">Imagen en Base64.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El logo guardado.</returns>
    [HttpPut("current/logo")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequestSizeLimit(1024 * 1024)]
    [ProducesResponseType<ApiResponse<CompanyLogo>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SaveLogo(CompanyLogo logo, CancellationToken cancellationToken)
    {
        var operationResponse = await logos.SaveAsync(CurrentCompany, logo, cancellationToken);
        return operationResponse.Status ? Ok(operationResponse) : StatusCode(operationResponse.HttpStatusCode, operationResponse);
    }

    /// <summary>Quita el logo de la empresa activa.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><c>true</c> al quitarlo.</returns>
    [HttpDelete("current/logo")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveLogo(CancellationToken cancellationToken)
    {
        var operationResponse = await logos.RemoveAsync(CurrentCompany, cancellationToken);
        return operationResponse.Status ? Ok(operationResponse) : StatusCode(operationResponse.HttpStatusCode, operationResponse);
    }

    /// <summary>Da de baja el acceso de la persona autenticada a la empresa activa sin borrar su historial.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Sin contenido cuando el acceso se dio de baja.</returns>
    [HttpPost("current/leave")]
    [RequiresReauthentication]
    public async Task<IActionResult> Exit(CancellationToken cancellationToken)
    {
        var operationResponse = await companies.ExitAsync(CurrentCompany, CurrentUser, cancellationToken);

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
    [HttpPost("current/deactivate")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    public async Task<IActionResult> Deactivate(CancellationToken cancellationToken)
    {
        var operationResponse = await companies.DeactivateAsync(CurrentCompany, CurrentUser, cancellationToken);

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