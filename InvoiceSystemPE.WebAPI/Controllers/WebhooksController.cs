using InvoiceSystemPE.Application.Webhooks;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Destinos HTTPS que reciben eventos de la empresa para integraciones externas.</summary>
[Authorize]
[Route("api/webhooks")]
[RequierePermiso(Permisos.EmpresaEditar)]
public sealed class WebhooksController(IWebhooksService webhooks) : ApiController
{
    /// <summary>Eventos a los que se puede suscribir un webhook (código y descripción).</summary>
    /// <returns>La lista de eventos disponibles.</returns>
    [HttpGet("eventos")]
    [ProducesResponseType<InvoiceSystemPE.WebAPI.Respuestas.ApiResponse<object>>(StatusCodes.Status200OK)]
    public IActionResult Eventos()
    {
        return Ok(webhooks.Eventos());
    }

    /// <summary>Historial de las últimas entregas de un webhook: evento, estado, intentos y respuesta HTTP.</summary>
    /// <param name="idPublico">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Las entregas más recientes primero.</returns>
    [HttpGet("{idPublico:guid}/entregas")]
    public async Task<IActionResult> Entregas(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await webhooks.EntregasAsync(idPublico, cancellationToken), Ok);
    }

    /// <summary>Lista los webhooks de la empresa activa sin revelar secretos.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Los destinos configurados.</returns>
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        return Responder(await webhooks.ListarAsync(cancellationToken), Ok);
    }

    /// <summary>Crea un webhook HTTPS y devuelve su secreto una sola vez.</summary>
    /// <param name="datos">URL, eventos y estado inicial.</param>
    /// <param name="cancellationToken">Cancela la creación.</param>
    /// <returns>El destino creado y el secreto para guardar en el integrador.</returns>
    [HttpPost]
    [RequiereReautenticacion]
    public async Task<IActionResult> Crear(DatosWebhook datos, CancellationToken cancellationToken)
    {
        return Responder(await webhooks.CrearAsync(EmpresaActual, datos, cancellationToken), x => StatusCode(StatusCodes.Status201Created, x));
    }

    /// <summary>Actualiza URL, eventos o estado de un webhook.</summary>
    /// <param name="idPublico">Identificador público del webhook.</param>
    /// <param name="datos">Datos nuevos.</param>
    /// <param name="cancellationToken">Cancela la actualización.</param>
    /// <returns>El destino actualizado.</returns>
    [HttpPut("{idPublico:guid}")]
    [RequiereReautenticacion]
    public async Task<IActionResult> Actualizar(Guid idPublico, DatosWebhook datos, CancellationToken cancellationToken)
    {
        return Responder(await webhooks.ActualizarAsync(idPublico, datos, cancellationToken), Ok);
    }

    /// <summary>Revoca el secreto anterior y devuelve el nuevo secreto una sola vez.</summary>
    /// <param name="idPublico">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El webhook con su secreto nuevo.</returns>
    [HttpPost("{idPublico:guid}/regenerar-secreto")]
    [RequiereReautenticacion]
    public async Task<IActionResult> RegenerarSecreto(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await webhooks.RegenerarSecretoAsync(idPublico, cancellationToken), Ok);
    }

    /// <summary>Elimina un webhook y su historial de entregas.</summary>
    /// <param name="idPublico">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Cancela la eliminación.</param>
    /// <returns>Sin contenido cuando se eliminó.</returns>
    [HttpDelete("{idPublico:guid}")]
    [RequiereReautenticacion]
    public async Task<IActionResult> Eliminar(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await webhooks.EliminarAsync(idPublico, cancellationToken), _ => NoContent());
    }
}