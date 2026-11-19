using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Infrastructure.Verificacion;

/// <summary>
/// Verificación sin proveedor: ningún canal está disponible, no envía nada y no acepta códigos. Se reemplaza por un
/// adaptador real (por ejemplo, Twilio Verify) cuando existan credenciales en User Secrets o Key Vault.
/// </summary>
public sealed class VerificacionDeshabilitada(ILogger<VerificacionDeshabilitada> logger) : IServicioVerificacion
{
    /// <inheritdoc />
    public bool EstaDisponible(CanalVerificacion canal) => false;

    /// <inheritdoc />
    public Task<bool> EnviarCodigoAsync(string destino, CanalVerificacion canal, CancellationToken cancellationToken = default)
    {
        logger.LogWarning("No se envió el código de verificación ({Canal}) porque no hay proveedor configurado.", canal);
        return Task.FromResult(false);
    }

    /// <inheritdoc />
    public Task<bool> ComprobarCodigoAsync(string destino, string codigo, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }
}