using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Infrastructure.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Recepción de notificaciones (IPN) de Izipay. Apagada por defecto (<c>Payments:Izipay:EnabledNotifications</c>).
/// Solo HTTPS, cuerpo acotado y firma HMAC obligatoria; nada del navegador acredita un pago. No se guarda el cuerpo.
/// </summary>
[AllowAnonymous]
[SkipStatusCodePages]
[Route("api/notifications/izipay")]
public sealed class IzipayNotificationController(IOptions<IzipaySessionOptions> options, IIzipayNotificationProcessor processor) : ControllerBase
{
    /// <summary>Recibe una notificación de Izipay.</summary>
    /// <param name="transactionId">Identificador de transacción recibido en la cabecera.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>200 si se procesó o descartó; 400 si la firma o los datos no son válidos; 503 para que se reintente.</returns>
    [HttpPost]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    public async Task<IActionResult> Receive([FromHeader(Name = "transactionId")] string transactionId, CancellationToken cancellationToken)
    {
        var max = options.Value.MaxNotificationBytes;
        if (!options.Value.Enabled || !options.Value.EnabledNotifications || max <= 0)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (!Request.IsHttps)
        {
            return BadRequest();
        }

        if (Request.ContentLength > max)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        await using var memory = new MemoryStream();
        var buffer = new byte[4096];
        int readItems;
        while ((readItems = await Request.Body.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memory.Length + readItems > max)
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            await memory.WriteAsync(buffer.AsMemory(0, readItems), cancellationToken);
        }

        ReceivedIzipayNotification notification;
        try
        {
            memory.Position = 0;
            using var document = await JsonDocument.ParseAsync(memory, cancellationToken: cancellationToken);
            var root = document.RootElement;
            notification = new ReceivedIzipayNotification(transactionId, root.GetProperty("transactionId").GetString(), root.GetProperty("payloadHttp").GetString(), root.GetProperty("signature").GetString());
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return BadRequest();
        }

        var result = await processor.ProcessAsync(notification, cancellationToken);
        if (result.FailureType == ErrorType.Invalid)
        {
            return BadRequest();
        }

        if (result.Status)
        {
            return Ok();
        }
        else
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}