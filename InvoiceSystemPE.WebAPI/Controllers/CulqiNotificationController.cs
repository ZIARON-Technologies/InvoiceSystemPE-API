using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Infrastructure.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Recepción de notificaciones de la pasarela de prueba.</summary>
[AllowAnonymous]
[SkipStatusCodePages]
[Route("api/notifications/culqi")]
public sealed class CulqiNotificationController(IOptions<CulqiOptions> options, IPaymentEventProcessor processor) : ControllerBase
{
    /// <summary>Consulta el evento y la orden en Culqi; no confía en el estado del cuerpo recibido.</summary>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Confirmación de recepción o error temporal para reintento.</returns>
    [HttpPost]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        var config = options.Value.Notifications;
        if (config is null || !config.Enabled || !options.Value.Enabled || config.MaxBytes <= 0 || string.IsNullOrWhiteSpace(config.User) || config.User.Contains(':') || config.User.Length > 20 || string.IsNullOrWhiteSpace(config.Password) || config.Password.Length < 32)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (!Request.IsHttps || Request.Headers.Authorization.Count != 1)
        {
            return Unauthorized();
        }

        var expected = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{config.User}:{config.Password}"));
        var received = Request.Headers.Authorization.ToString();
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(expected)), SHA256.HashData(Encoding.UTF8.GetBytes(received))))
        {
            return Unauthorized();
        }

        if (Request.ContentLength > config.MaxBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        await using var memory = new MemoryStream();
        var buffer = new byte[4096];
        int readItems;
        while ((readItems = await Request.Body.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memory.Length + readItems > config.MaxBytes)
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            await memory.WriteAsync(buffer.AsMemory(0, readItems), cancellationToken);
        }

        string id;
        try
        {
            memory.Position = 0;
            using var document = await JsonDocument.ParseAsync(memory, cancellationToken: cancellationToken);
            id = document.RootElement.GetProperty("id").GetString();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return BadRequest();
        }

        var result = await processor.ProcessAsync(id, cancellationToken);
        if (result.FailureType == Application.Shared.ErrorType.Invalid)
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