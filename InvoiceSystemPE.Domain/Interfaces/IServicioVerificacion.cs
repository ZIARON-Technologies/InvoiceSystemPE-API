namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Medio por el que un proveedor externo entrega un código de verificación al teléfono del usuario.</summary>
public enum CanalVerificacion
{
    /// <summary>Mensaje de texto.</summary>
    Sms = 1,

    /// <summary>Llamada de voz que dicta el código.</summary>
    Llamada = 2,

    /// <summary>Mensaje de WhatsApp.</summary>
    WhatsApp = 3
}

/// <summary>
/// Verificación con un proveedor externo que genera, envía y comprueba códigos por su cuenta (por ejemplo, Twilio
/// Verify), por cualquiera de los canales de <see cref="CanalVerificacion"/>. Sirve para verificar el teléfono y como
/// <b>respaldo</b> de acceso; nunca es la única protección: la principal es la aplicación autenticadora (TOTP),
/// porque un mensaje o una llamada se pueden desviar con un cambio fraudulento de SIM (SIM swapping). Las
/// credenciales del proveedor van solo en User Secrets (local) o Key Vault (nube).
/// </summary>
public interface IServicioVerificacion
{
    /// <summary>Indica si el canal tiene un proveedor configurado y habilitado.</summary>
    /// <param name="canal">Canal a consultar.</param>
    /// <returns><see langword="true"/> si se puede usar.</returns>
    bool EstaDisponible(CanalVerificacion canal);

    /// <summary>Pide al proveedor enviar un código al destino por el canal indicado.</summary>
    /// <param name="destino">Teléfono en formato E.164 (por ejemplo, +51987654321).</param>
    /// <param name="canal">Canal por el que se envía.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si el proveedor aceptó el envío.</returns>
    Task<bool> EnviarCodigoAsync(string destino, CanalVerificacion canal, CancellationToken cancellationToken = default);

    /// <summary>Comprueba con el proveedor el código que escribió el usuario.</summary>
    /// <param name="destino">El mismo destino al que se envió.</param>
    /// <param name="codigo">Código recibido.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si el código es correcto y sigue vigente.</returns>
    Task<bool> ComprobarCodigoAsync(string destino, string codigo, CancellationToken cancellationToken = default);
}