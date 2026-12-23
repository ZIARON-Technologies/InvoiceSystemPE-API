using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Infrastructure.Pagos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Recepción de notificaciones (IPN) de Izipay. Apagada por defecto (<c>Pagos:Izipay:NotificacionesHabilitadas</c>).
/// Solo HTTPS, cuerpo acotado y firma HMAC obligatoria; nada del navegador acredita un pago. No se guarda el cuerpo.
/// </summary>
[AllowAnonymous]
[SkipStatusCodePages]
[Route("api/notificaciones/izipay")]
public sealed class NotificacionesIzipayController(IOptions<OpcionesSesionIzipay> opciones, IProcesadorNotificacionesIzipay procesador) : ControllerBase
{
    /// <summary>Recibe una notificación de Izipay.</summary>
    /// <param name="transactionId">Identificador de transacción recibido en la cabecera.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>200 si se procesó o descartó; 400 si la firma o los datos no son válidos; 503 para que se reintente.</returns>
    [HttpPost]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    public async Task<IActionResult> Recibir([FromHeader(Name = "transactionId")] string transactionId, CancellationToken cancellationToken)
    {
        var maximo = opciones.Value.MaxBytesNotificacion;
        if (!opciones.Value.Habilitado || !opciones.Value.NotificacionesHabilitadas || maximo <= 0)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (!Request.IsHttps)
        {
            return BadRequest();
        }

        if (Request.ContentLength > maximo)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        await using var memoria = new MemoryStream();
        var buffer = new byte[4096];
        int leidos;
        while ((leidos = await Request.Body.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memoria.Length + leidos > maximo)
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge);
            }

            await memoria.WriteAsync(buffer.AsMemory(0, leidos), cancellationToken);
        }

        NotificacionIzipayRecibida notificacion;
        try
        {
            memoria.Position = 0;
            using var documento = await JsonDocument.ParseAsync(memoria, cancellationToken: cancellationToken);
            var raiz = documento.RootElement;
            notificacion = new NotificacionIzipayRecibida(transactionId, raiz.GetProperty("transactionId").GetString(), raiz.GetProperty("payloadHttp").GetString(), raiz.GetProperty("signature").GetString());
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return BadRequest();
        }

        var resultado = await procesador.ProcesarAsync(notificacion, cancellationToken);
        if (resultado.FailureType == ErrorType.Invalid)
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