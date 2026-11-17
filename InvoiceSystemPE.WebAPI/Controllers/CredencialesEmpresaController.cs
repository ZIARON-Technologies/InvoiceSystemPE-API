using InvoiceSystemPE.Application.Empresas;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace InvoiceSystemPE.WebAPI.Controllers;
/// <summary>Certificado digital y credenciales SOL de producción. Los secretos se guardan en Key Vault.</summary>
[Authorize]
[Route("api/configuracion/certificado")]
public sealed class CredencialesEmpresaController(ICredencialesEmpresaService credenciales) : ApiController
{
    [HttpGet][RequierePermiso(Permisos.EmpresaEditar)] public async Task<IActionResult> Obtener(CancellationToken ct) => Responder(await credenciales.ObtenerAsync(EmpresaActual, ct), Ok);
    [HttpPut][RequierePermiso(Permisos.EmpresaEditar)] public async Task<IActionResult> Guardar(DatosCredencialEmpresa datos, CancellationToken ct) => Responder(await credenciales.GuardarAsync(EmpresaActual, datos, ct), Ok);
}