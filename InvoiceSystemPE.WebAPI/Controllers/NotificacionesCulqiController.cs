using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Infrastructure.Pagos;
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
[Route("api/notificaciones/culqi")]
public sealed class NotificacionesCulqiController(IOptions<OpcionesCulqi> opciones, IProcesadorEventosPago procesador) : ControllerBase
{
    /// <summary>Consulta el evento y la orden en Culqi; no confía en el estado del cuerpo recibido.</summary>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Confirmación de recepción o error temporal para reintento.</returns>
    [HttpPost]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    public async Task<IActionResult> Recibir(CancellationToken cancellationToken)
    {
        var config = opciones.Value.Notificaciones;
        if (config is null || !config.Habilitado || !opciones.Value.Habilitado || config.MaxBytes <= 0 || string.IsNullOrWhiteSpace(config.Usuario) || config.Usuario.Contains(':') || config.Usuario.Length > 20 || string.IsNullOrWhiteSpace(config.Clave) || config.Clave.Length < 32)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (!Request.IsHttps || Request.Headers.Authorization.Count != 1)
        {
            return Unauthorized();
        }

        var esperado = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{config.Usuario}:{config.Clave}"));
        var recibido = Request.Headers.Authorization.ToString();
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(esperado)), SHA256.HashData(Encoding.UTF8.GetBytes(recibido))))
        {
            return Unauthorized();
        }

        if (Request.ContentLength > config.MaxBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        await using var memoria = new MemoryStream();
        var buffer = new byte[4096];
        int leidos;
        while ((leidos = await Request.Body.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memoria.Length + leidos > config.MaxBytes)
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            await memoria.WriteAsync(buffer.AsMemory(0, leidos), cancellationToken);
        }

        string id;
        try
        {
            memoria.Position = 0;
            using var documento = await JsonDocument.ParseAsync(memoria, cancellationToken: cancellationToken);
            id = documento.RootElement.GetProperty("id").GetString();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return BadRequest();
        }

        var resultado = await procesador.ProcesarAsync(id, cancellationToken);
        if (resultado.FailureType == Application.Comun.ErrorType.Invalid)
        {
            return BadRequest();
        }

        if (resultado.Status)
        {
            return Ok();
        }
        else
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}