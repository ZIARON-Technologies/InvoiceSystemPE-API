using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>Catálogo de planes de prueba para el registro de cuentas.</summary>
internal sealed class InMemoryTestPlans : ISubscriptionRepository
{
    public Task<bool> ObservedCreditAsync(int accountId, long periodId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public IReadOnlyList<SubscriptionPlan> Plans { get; set; } = [new SubscriptionPlan { Id = 9, Code = "TRIAL", Active = true, MaxMonthlyDocuments = 100 }];

    public Task<IReadOnlyList<SubscriptionPlan>> ListPlansAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Plans);
    }

    public Task<Subscription> CurrentAsync(int accountId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<(int Companies, int Users, int MonthDocuments)> UsagesAsync(int accountId, DateTime fromUtc, DateTime untilUtc, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<bool> QuotaUsaUserAsync(int accountId, int userId, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }
}