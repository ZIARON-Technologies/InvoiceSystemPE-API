using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Logging;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.Verification;

/// <summary>
/// Verificación sin proveedor: ningún canal está disponible, no envía nada y no acepta códigos. Se reemplaza por un
/// adaptador real (por ejemplo, Twilio Verify) cuando existan credenciales en User Secrets o Key Vault.
/// </summary>
public sealed class DisabledVerification(ILogger<DisabledVerification> logger) : IVerificationService
{
    /// <summary>Indica si el canal tiene un proveedor configurado y habilitado.</summary>
    /// <param name="channel">Canal a consultar.</param>
    /// <returns><see langword="true"/> si se puede usar.</returns>
    public bool IsAvailable(VerificationChannel channel) => false;

    /// <summary>Pide al proveedor enviar un código al destino por el canal indicado.</summary>
    /// <param name="destination">Teléfono en formato E.164 (por ejemplo, +51987654321).</param>
    /// <param name="channel">Canal por el que se envía.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si el proveedor aceptó el envío.</returns>
    public Task<bool> SendCodeAsync(string destination, VerificationChannel channel, CancellationToken cancellationToken = default)
    {
        logger.LogWarning(AppResponseMessages.TechnicalLogs.Message028, channel);
        return Task.FromResult(false);
    }

    /// <summary>Comprueba con el proveedor el código que escribió el usuario.</summary>
    /// <param name="destination">El mismo destino al que se envió.</param>
    /// <param name="code">Código recibido.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si el código es correcto y sigue vigente.</returns>
    public Task<bool> CheckCodeAsync(string destination, string code, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }
}