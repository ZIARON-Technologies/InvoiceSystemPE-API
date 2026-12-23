using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace InvoiceSystemPE.WebAPI.Controllers;
/// <summary>
/// Certificado digital y credenciales SOL de producción. Los secretos se guardan en Key Vault.
/// </summary>
[Authorize]
[Route("api/configuracion/certificado")]
public sealed class CredencialesEmpresaController(ICredencialesEmpresaService credenciales) : ApiController
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CredencialEmpresaDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(CancellationToken ct)
    {
        var operationResponse = await credenciales.ObtenerAsync(EmpresaActual, ct);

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
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="ct">Valor de entrada 'ct'.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut]
    [RequestSizeLimit(CredencialesEmpresaService.BytesMaximosSolicitud)]
    [RequiereReautenticacion]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CredencialEmpresaDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Guardar(DatosCredencialEmpresa datos, CancellationToken ct)
    {
        var operationResponse = await credenciales.GuardarAsync(EmpresaActual, datos, ct);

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