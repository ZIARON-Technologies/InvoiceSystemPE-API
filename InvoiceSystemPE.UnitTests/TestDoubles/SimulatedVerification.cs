using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>Proveedor de verificación por teléfono simulado: con <see cref="Enabled"/> acepta el código "246810".</summary>
internal sealed class SimulatedVerification : IVerificationService
{
    /// <summary>Código que acepta el proveedor simulado.</summary>
    public const string ValidCode = "246810";

    /// <summary>Si hay proveedor.</summary>
    public bool Enabled { get; set; }

    /// <summary>Destinos a los que se envió un código.</summary>
    public List<(string Destination, VerificationChannel Channel)> Submissions { get; } = [];

    /// <summary>Indica si el canal tiene un proveedor configurado y habilitado.</summary>
    /// <param name="channel">Canal a consultar.</param>
    /// <returns><see langword="true"/> si se puede usar.</returns>
    public bool IsAvailable(VerificationChannel channel) => Enabled && channel != VerificationChannel.WhatsApp;

    /// <summary>Pide al proveedor enviar un código al destino por el canal indicado.</summary>
    /// <param name="destination">Teléfono en formato E.164 (por ejemplo, +51987654321).</param>
    /// <param name="channel">Canal por el que se envía.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si el proveedor aceptó el envío.</returns>
    public Task<bool> SendCodeAsync(string destination, VerificationChannel channel, CancellationToken cancellationToken = default)
    {
        Submissions.Add((destination, channel));
        return Task.FromResult(Enabled);
    }

    /// <summary>Comprueba con el proveedor el código que escribió el usuario.</summary>
    /// <param name="destination">El mismo destino al que se envió.</param>
    /// <param name="code">Código recibido.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si el código es correcto y sigue vigente.</returns>
    public Task<bool> CheckCodeAsync(string destination, string code, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Enabled && Submissions.Exists(e => e.Destination == destination) && code == ValidCode);
    }
}