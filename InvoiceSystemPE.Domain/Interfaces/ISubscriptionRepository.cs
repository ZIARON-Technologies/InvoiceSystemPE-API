using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Estado comercial de cuentas y consumos para aplicar límites sin duplicar consultas.
/// </summary>
public interface ISubscriptionRepository
{
    /// <summary>Comprueba si el crédito propio o heredado de un período tiene una devolución registrada.</summary>
    Task<bool> ObservedCreditAsync(int accountId, long periodId, CancellationToken cancellationToken = default);

    /// <summary>Planes activos para compararlos en la pantalla comercial.</summary>
    Task<IReadOnlyList<SubscriptionPlan>> ListPlansAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Subscription> CurrentAsync(int accountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="fromUtc">Valor de entrada 'fromUtc'.</param>
    /// <param name="untilUtc">Fin exclusivo del período de consumo en UTC.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<(int Companies, int Users, int MonthDocuments)> UsagesAsync(int accountId, DateTime fromUtc, DateTime untilUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si una persona ya consume el cupo de usuarios de la cuenta por administrarla o por tener acceso vigente
    /// a cualquiera de sus empresas.
    /// </summary>
    /// <param name="accountId">Cuenta dueña de las empresas.</param>
    /// <param name="userId">Persona a consultar.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns><see langword="true"/> si la persona ya está incluida en el cupo.</returns>
    Task<bool> QuotaUsaUserAsync(int accountId, int userId, CancellationToken cancellationToken = default);
}