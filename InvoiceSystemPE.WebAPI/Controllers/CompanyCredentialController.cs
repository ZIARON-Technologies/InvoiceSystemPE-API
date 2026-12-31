using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Companies;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace InvoiceSystemPE.WebAPI.Controllers;
/// <summary>
/// Certificado digital y credenciales SOL de producción. Los secretos se guardan en Key Vault.
/// </summary>
[Authorize]
[Route("api/settings/certificate")]
public sealed class CompanyCredentialController(ICompanyCredentialService credentials) : ApiController
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.CredentialCompany)]
    [ProducesResponseType<ApiResponse<CompanyCredentialDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var operationResponse = await credentials.GetAsync(CurrentCompany, ct);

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
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut]
    [RequestSizeLimit(CompanyCredentialService.RequestMaxBytes)]
    [RequiresReauthentication]
    [RequiresPermission(Permissions.CredentialCompany)]
    [ProducesResponseType<ApiResponse<CompanyCredentialDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Save(CompanyCredentialData data, CancellationToken ct)
    {
        var operationResponse = await credentials.SaveAsync(CurrentCompany, data, ct);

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