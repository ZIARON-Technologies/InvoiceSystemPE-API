using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Webhooks;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Destinos HTTPS que reciben eventos de la empresa para integraciones externas.</summary>
[Authorize]
[Route("api/webhooks")]
[RequiresPermission(Permissions.IntegrationsManage)]
public sealed class WebhooksController(IWebhooksService webhooks) : ApiController
{
    /// <summary>Eventos a los que se puede suscribir un webhook (código y descripción).</summary>
    /// <returns>La lista de eventos disponibles.</returns>
    [HttpGet("events")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<WebhookEvent>>>(StatusCodes.Status200OK)]
    public IActionResult Events()
    {
        var response = webhooks.Events();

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
    /// <param name="publicId">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Las entregas más recientes primero.</returns>
    [HttpGet("{publicId:guid}/deliveries")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<WebhookDeliveryItem>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Deliveries(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.DeliveriesAsync(publicId, cancellationToken);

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
    [ProducesResponseType<ApiResponse<IReadOnlyList<DetailWebhook>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.ListAsync(cancellationToken);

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
    /// <param name="data">URL, eventos y estado inicial.</param>
    /// <param name="cancellationToken">Cancela la creación.</param>
    /// <returns>El destino creado y el secreto para guardar en el integrador.</returns>
    [HttpPost]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<DetailWebhook>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(WebhookData data, CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.CreateAsync(CurrentCompany, data, cancellationToken);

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
    /// <param name="publicId">Identificador público del webhook.</param>
    /// <param name="data">Datos nuevos.</param>
    /// <param name="cancellationToken">Cancela la actualización.</param>
    /// <returns>El destino actualizado.</returns>
    [HttpPut("{publicId:guid}")]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<DetailWebhook>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid publicId, WebhookData data, CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.UpdateAsync(publicId, data, cancellationToken);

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
    /// <param name="publicId">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El webhook con su secreto nuevo.</returns>
    [HttpPost("{publicId:guid}/regenerate-secret")]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<DetailWebhook>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RegenerateSecret(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.RegenerateSecretAsync(publicId, cancellationToken);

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
    /// <param name="publicId">Identificador público del webhook.</param>
    /// <param name="cancellationToken">Cancela la eliminación.</param>
    /// <returns>Sin contenido cuando se eliminó.</returns>
    [HttpDelete("{publicId:guid}")]
    [RequiresReauthentication]
    public async Task<IActionResult> Delete(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await webhooks.DeleteAsync(publicId, cancellationToken);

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