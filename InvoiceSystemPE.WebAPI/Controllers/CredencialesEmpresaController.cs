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
    public async Task<IActionResult> Obtener(CancellationToken ct)
    {
        return Responder(await credenciales.ObtenerAsync(EmpresaActual, ct), Ok);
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
    public async Task<IActionResult> Guardar(DatosCredencialEmpresa datos, CancellationToken ct)
    {
        return Responder(await credenciales.GuardarAsync(EmpresaActual, datos, ct), Ok);
    }
}