using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consultas y registro de los avisos de renovación de suscripciones pagadas.</summary>
public interface IRenewalNoticeRepository
{
    /// <summary>
    /// Suscripciones activas y pagadas de cuentas activas cuyo período termina en el rango indicado, sin un período
    /// siguiente ya contratado ni bloqueo por pago.
    /// </summary>
    /// <param name="from">Inicio UTC del rango (inclusive).</param>
    /// <param name="until">Fin UTC del rango (exclusivo).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Suscripciones por vencer con los propietarios a quienes avisar.</returns>
    Task<IReadOnlyList<ExpiringSubscription>> ExpiringAsync(DateTime from, DateTime until, CancellationToken cancellationToken = default);

    /// <summary>Indica si el aviso ya se registró para la cuenta desde la fecha indicada.</summary>
    /// <param name="accountId">Cuenta avisada.</param>
    /// <param name="action">Acción de auditoría del aviso.</param>
    /// <param name="from">Inicio UTC del día del aviso.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns><see langword="true"/> si el aviso ya salió.</returns>
    Task<bool> RegisteredNoticeAsync(int accountId, string action, DateTime from, CancellationToken cancellationToken = default);

    /// <summary>Deja constancia del aviso en la auditoría de la cuenta.</summary>
    /// <param name="accountId">Cuenta avisada.</param>
    /// <param name="action">Acción de auditoría del aviso.</param>
    /// <param name="dateUtc">Fecha UTC del registro.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Tarea de la operación.</returns>
    Task RegisterNoticeAsync(int accountId, string action, DateTime dateUtc, CancellationToken cancellationToken = default);
}