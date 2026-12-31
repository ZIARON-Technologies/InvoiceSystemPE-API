namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>
/// Avisos por correo a los propietarios cuando el período pagado de su plan está por terminar (a 7, 3 y 1 día y el
/// mismo día). No avisa si ya hay un período siguiente contratado. Cada aviso sale una sola vez por cuenta y día
/// (queda en la auditoría), aunque el proceso corra varias veces. No cobra ni renueva nada.
/// </summary>
public interface IRenewalNoticeService
{
    /// <summary>Revisa y envía los avisos de renovación que correspondan hoy.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Cuántos correos se enviaron.</returns>
    Task<int> SendPendingAsync(CancellationToken cancellationToken = default);
}