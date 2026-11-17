using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.WebAPI.Publico.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Publico.V1;

/// <summary>API pública v1 para integradores. Requiere una API key limitada a una empresa.</summary>
[ApiController]
[Authorize(AuthenticationSchemes = AutenticacionApiKeyHandler.Esquema)]
[Route("api/v1/comprobantes")]
public sealed class ComprobantesPublicosV1Controller(IComprobantesService comprobantes) : InvoiceSystemPE.WebAPI.Controllers.ApiController
{
    /// <summary>Emite una factura, boleta o nota electrónica mediante la API key del integrador.</summary>
    [HttpPost]
    [EnableRateLimiting(Program.LimiteEmision)]
    public async Task<IActionResult> Emitir(DatosEmision datos, CancellationToken cancellationToken) =>
        Responder(await comprobantes.EmitirAsync(EmpresaActual, datos, cancellationToken), c => StatusCode(StatusCodes.Status201Created, c));

    /// <summary>Consulta un comprobante perteneciente a la empresa asociada a la API key.</summary>
    [HttpGet("{idPublico:guid}")]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken) =>
        Responder(await comprobantes.ObtenerAsync(idPublico, cancellationToken), Ok);
}