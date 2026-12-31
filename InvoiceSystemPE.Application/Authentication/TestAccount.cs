using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Crea la cuenta con el plan y la duración de prueba configurados.</summary>
public static class TestAccount
{
    /// <summary>Prepara una cuenta sin persistirla ni habilitar acceso a la API pública.</summary>
    /// <param name="user">Titular de la cuenta.</param>
    /// <param name="options">Plan y duración configurados para la prueba.</param>
    /// <param name="subscriptionRepository">Catálogo de planes activos.</param>
    /// <param name="roleTemplates">Perfiles predefinidos, con los textos en el idioma del titular.</param>
    /// <param name="clock">Fuente de tiempo UTC.</param>
    /// <param name="cancellationToken">Cancela la consulta del plan.</param>
    /// <returns>Cuenta preparada con su suscripción de prueba.</returns>
    public static async Task<Account> CreateAsync(AppUser user, TestOptions options, ISubscriptionRepository subscriptionRepository, IReadOnlyList<RoleTemplateOption> roleTemplates, TimeProvider clock, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(options.PlanCode) || options.DurationDays is < 1 or > 3650)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message001);
        }

        var plan = (await subscriptionRepository.ListPlansAsync(cancellationToken)).SingleOrDefault(p => p.Code == options.PlanCode);
        if (plan is null || plan.MonthlyPrice != 0 || plan.AnnualPrice != 0 || plan.MaxMonthlyDocuments is not > 0)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message002);
        }

        var start = clock.GetUtcNow().UtcDateTime;
        return new Account { Name = user.FullName, ContactEmail = user.Email, Roles = PredefinedRoles.Create(roleTemplates), Subscriptions = [new Subscription { PlanId = plan.Id, Status = SubscriptionStatus.Test, StartDate = start, TestEnd = start.AddDays(options.DurationDays), DocumentTestLimit = plan.MaxMonthlyDocuments }] };
    }
}