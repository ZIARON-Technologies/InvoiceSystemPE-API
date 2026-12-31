using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>Verificación por teléfono sin proveedor.</summary>
internal sealed class FakeVerification : IVerificationService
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
    public Task<bool> SendCodeAsync(string destination, VerificationChannel channel, CancellationToken cancellationToken = default) => Task.FromResult(false);

    /// <summary>Comprueba con el proveedor el código que escribió el usuario.</summary>
    /// <param name="destination">El mismo destino al que se envió.</param>
    /// <param name="code">Código recibido.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si el código es correcto y sigue vigente.</returns>
    public Task<bool> CheckCodeAsync(string destination, string code, CancellationToken cancellationToken = default) => Task.FromResult(false);
}