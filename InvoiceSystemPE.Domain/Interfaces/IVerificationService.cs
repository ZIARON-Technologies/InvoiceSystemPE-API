using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Verificación con un proveedor externo que genera, envía y comprueba códigos por su cuenta (por ejemplo, Twilio
/// Verify), por cualquiera de los canales de <see cref="VerificationChannel"/>. Sirve para verificar el teléfono y como
/// <b>respaldo</b> de acceso; nunca es la única protección: la principal es la aplicación autenticadora (TOTP),
/// porque un mensaje o una llamada se pueden desviar con un cambio fraudulento de SIM (SIM swapping). Las
/// credenciales del proveedor van solo en User Secrets (local) o Key Vault (nube).
/// </summary>
public interface IVerificationService
{
    /// <summary>Indica si el canal tiene un proveedor configurado y habilitado.</summary>
    /// <param name="channel">Canal a consultar.</param>
    /// <returns><see langword="true"/> si se puede usar.</returns>
    bool IsAvailable(VerificationChannel channel);

    /// <summary>Pide al proveedor enviar un código al destino por el canal indicado.</summary>
    /// <param name="destination">Teléfono en formato E.164 (por ejemplo, +51987654321).</param>
    /// <param name="channel">Canal por el que se envía.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si el proveedor aceptó el envío.</returns>
    Task<bool> SendCodeAsync(string destination, VerificationChannel channel, CancellationToken cancellationToken = default);

    /// <summary>Comprueba con el proveedor el código que escribió el usuario.</summary>
    /// <param name="destination">El mismo destino al que se envió.</param>
    /// <param name="code">Código recibido.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si el código es correcto y sigue vigente.</returns>
    Task<bool> CheckCodeAsync(string destination, string code, CancellationToken cancellationToken = default);
}