using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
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
    [ProducesResponseType<ApiResponse<IReadOnlyList<EventoWebhook>>>(StatusCodes.Status200OK)]
    public IActionResult Eventos()
    {
        var response = webhooks.Eventos();

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Historial de las últimas entregas de un webhook: evento, estado, intentos y respuesta HTTP.</summary>
    /// <param name="idPublico">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Las entregas más recientes primero.</returns>
    [HttpGet("{idPublico:guid}/entregas")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<EntregaWebhook>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Entregas(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.EntregasAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista los webhooks de la empresa activa sin revelar secretos.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Los destinos configurados.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<WebhookDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.ListarAsync(cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Crea un webhook HTTPS y devuelve su secreto una sola vez.</summary>
    /// <param name="datos">URL, eventos y estado inicial.</param>
    /// <param name="cancellationToken">Cancela la creación.</param>
    /// <returns>El destino creado y el secreto para guardar en el integrador.</returns>
    [HttpPost]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<WebhookDetalle>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear(DatosWebhook datos, CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.CrearAsync(EmpresaActual, datos, cancellationToken);

        if (operationResponse.Status)
        {
            return StatusCode(StatusCodes.Status201Created, operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Actualiza URL, eventos o estado de un webhook.</summary>
    /// <param name="idPublico">Identificador público del webhook.</param>
    /// <param name="datos">Datos nuevos.</param>
    /// <param name="cancellationToken">Cancela la actualización.</param>
    /// <returns>El destino actualizado.</returns>
    [HttpPut("{idPublico:guid}")]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<WebhookDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Actualizar(Guid idPublico, DatosWebhook datos, CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.ActualizarAsync(idPublico, datos, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Revoca el secreto anterior y devuelve el nuevo secreto una sola vez.</summary>
    /// <param name="idPublico">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El webhook con su secreto nuevo.</returns>
    [HttpPost("{idPublico:guid}/regenerar-secreto")]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<WebhookDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RegenerarSecreto(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.RegenerarSecretoAsync(idPublico, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Elimina un webhook y su historial de entregas.</summary>
    /// <param name="idPublico">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Cancela la eliminación.</param>
    /// <returns>Sin contenido cuando se eliminó.</returns>
    [HttpDelete("{idPublico:guid}")]
    [RequiereReautenticacion]
    public async Task<IActionResult> Eliminar(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.EliminarAsync(idPublico, cancellationToken);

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