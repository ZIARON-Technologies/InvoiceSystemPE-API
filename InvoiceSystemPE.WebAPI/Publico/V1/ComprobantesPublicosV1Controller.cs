using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.WebAPI.Publico.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Publico.V1;

/// <summary>
/// API pública v1 para integradores. Requiere una API key limitada a una empresa.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = AutenticacionApiKeyHandler.Esquema)]
[Route("api/v1/comprobantes")]
public sealed class ComprobantesPublicosV1Controller(IComprobantesService comprobantes) : InvoiceSystemPE.WebAPI.Controllers.ApiController
{
    /// <summary>
    /// Emite una factura, boleta o nota electrónica mediante la API key del integrador.
    /// </summary>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [EnableRateLimiting(Program.LimiteEmision)]
    public async Task<IActionResult> Emitir(DatosEmision datos, CancellationToken cancellationToken)
    {
        return Responder(await comprobantes.EmitirAsync(EmpresaActual, datos, cancellationToken), c => StatusCode(StatusCodes.Status201Created, c));
    }

    /// <summary>
    /// Consulta un comprobante perteneciente a la empresa asociada a la API key.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{idPublico:guid}")]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await comprobantes.ObtenerAsync(idPublico, cancellationToken), Ok);
    }
}