namespace InvoiceSystemPE.Application.Panel;

/// <summary>
/// Alertas por correo para los administradores de cada empresa. Hoy: certificado digital por vencer (a 30, 7 y 1 día
/// y el mismo día), porque sin certificado vigente no se puede emitir. Cada aviso sale una sola vez por empresa y día
/// (queda en la auditoría), aunque el proceso corra varias veces.
/// </summary>
public interface IEmailAlertsService
{
    /// <summary>Revisa y envía las alertas que correspondan hoy.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Cuántos correos se enviaron.</returns>
    Task<int> SendPendingAsync(CancellationToken cancellationToken = default);
}