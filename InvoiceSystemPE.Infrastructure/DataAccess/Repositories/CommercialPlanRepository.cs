using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Actualiza planes bajo bloqueo y conserva una fotografía auditada.</summary>
public sealed class CommercialPlanRepository(AppDbContext db) : ICommercialPlanRepository
{
    /// <summary>
    /// Crea o reemplaza la traducción del plan a un idioma si la versión del plan coincide, junto con su auditoría.
    /// </summary>
    /// <param name="code">Código del plan.</param>
    /// <param name="language">Código BCP 47 del idioma (activo y distinto del idioma por defecto).</param>
    /// <param name="changes">Textos traducidos y versión observada.</param>
    /// <param name="audit">Registro de auditoría que se guarda con el cambio.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si se guardó; <c>false</c> si el plan o el idioma no existen, o la versión cambió.</returns>
    public async Task<bool> UpdateTranslationAsync(string code, string language, PlanTranslationChanges changes, AuditLog audit, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message042);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AuthorizedAsync(audit, cancellationToken))
        {
            return false;
        }

        var plan = await db.Plans.Include(x => x.Benefits).SingleOrDefaultAsync(x => x.Code == code, cancellationToken);
        var languageRow = await db.Languages.SingleOrDefaultAsync(x => x.Code == language && x.Active && !x.IsDefault, cancellationToken);
        if (plan is null || languageRow is null || plan.ModifiedAt != changes.ExpectedVersion || plan.Benefits.Count != changes.Benefits.Count)
        {
            return false;
        }

        var translation = await db.PlanTranslations.Include(x => x.Benefits).SingleOrDefaultAsync(x => x.PlanId == plan.Id && x.LanguageId == languageRow.Id, cancellationToken);
        audit.Detail = JsonSerializer.Serialize(new { language, previous = translation is null ? null : new { translation.Name, translation.Description, Benefits = translation.Benefits.OrderBy(b => b.Order).Select(b => b.Text).ToArray() }, newItem = changes });
        if (translation is null)
        {
            translation = new PlanTranslation { PlanId = plan.Id, LanguageId = languageRow.Id };
            db.PlanTranslations.Add(translation);
        }
        else
        {
            db.Set<PlanTranslationBenefit>().RemoveRange(translation.Benefits);
            translation.Benefits.Clear();
        }

        translation.Name = changes.Name;
        translation.Description = changes.Description;
        for (var i = 0; i < changes.Benefits.Count; i++)
        {
            translation.Benefits.Add(new PlanTranslationBenefit { Text = changes.Benefits[i], Order = checked((short)(i + 1)) });
        }

        db.Entry(plan).Property(x => x.ModifiedAt).IsModified = true;
        db.Audits.Add(audit);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <summary>Reemplaza los beneficios si la versión del plan coincide.</summary>
    public async Task<bool> UpdateBenefitsAsync(string code, PlanBenefitChanges changes, AuditLog audit, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message042);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AuthorizedAsync(audit, cancellationToken))
        {
            return false;
        }

        var plan = db.Database.IsSqlServer()
            ? await db.Plans.FromSql($"SELECT * FROM [Platform].[SubscriptionPlan] WITH (UPDLOCK, HOLDLOCK) WHERE [Code] = {code}").SingleOrDefaultAsync(cancellationToken)
            : await db.Plans.SingleOrDefaultAsync(x => x.Code == code, cancellationToken);
        if (plan is not null)
        {
            await db.Entry(plan).ReloadAsync(cancellationToken);
        }

        if (plan is null || plan.ModifiedAt != changes.ExpectedVersion)
        {
            return false;
        }

        var previous = await db.Set<PlanBenefit>().Where(x => x.PlanId == plan.Id).OrderBy(x => x.Order).ToListAsync(cancellationToken);
        audit.Detail = JsonSerializer.Serialize(new { previous = previous.Select(x => x.Text).ToArray(), newItems = changes.Benefits });
        db.Set<PlanBenefit>().RemoveRange(previous);
        for (var i = 0; i < changes.Benefits.Count; i++)
        {
            db.Set<PlanBenefit>().Add(new PlanBenefit { PlanId = plan.Id, Text = changes.Benefits[i], Order = checked((short)(i + 1)) });
        }

        db.Entry(plan).Property(x => x.ModifiedAt).IsModified = true;
        db.Audits.Add(audit);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<SubscriptionPlan>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await db.Plans.AsNoTracking().AsSplitQuery().Include(x => x.Benefits).Include(x => x.Translations).ThenInclude(t => t.Language).Include(x => x.Translations).ThenInclude(t => t.Benefits).OrderBy(x => x.Order).ThenBy(x => x.Id).ToListAsync(cancellationToken);
    }

    /// <summary>Actualiza si la versión observada coincide, junto con su auditoría.</summary>
    public async Task<bool> UpdateAsync(string code, CommercialPlanChanges changes, AuditLog audit, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message042);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AuthorizedAsync(audit, cancellationToken))
        {
            return false;
        }

        var plan = db.Database.IsSqlServer()
            ? await db.Plans.FromSql($"SELECT * FROM [Platform].[SubscriptionPlan] WITH (UPDLOCK, HOLDLOCK) WHERE [Code] = {code}").SingleOrDefaultAsync(cancellationToken)
            : await db.Plans.SingleOrDefaultAsync(x => x.Code == code, cancellationToken);
        if (plan is not null)
        {
            await db.Entry(plan).ReloadAsync(cancellationToken);
        }

        if (plan is null || plan.ModifiedAt != changes.ExpectedVersion
            || plan.MonthlyPrice == 0 && plan.AnnualPrice == 0 && (changes.MonthlyPrice != 0 || changes.AnnualPrice != 0 || changes.AllowsApi || !changes.Active)
            || (plan.MonthlyPrice != 0 || plan.AnnualPrice != 0) && changes.MonthlyPrice == 0 && changes.AnnualPrice == 0)
        {
            return false;
        }

        var previous = new { plan.Name, plan.Description, plan.MonthlyPrice, plan.AnnualPrice, plan.MaxCompanies, plan.MaxUsers, plan.MaxMonthlyDocuments, plan.AllowsApi, plan.Active };
        plan.Name = changes.Name;
        plan.Description = changes.Description;
        plan.MonthlyPrice = changes.MonthlyPrice;
        plan.AnnualPrice = changes.AnnualPrice;
        plan.MaxCompanies = changes.MaxCompanies;
        plan.MaxUsers = changes.MaxUsers;
        plan.MaxMonthlyDocuments = changes.MaxMonthlyDocuments;
        plan.AllowsApi = changes.AllowsApi;
        plan.Active = changes.Active;
        audit.Detail = JsonSerializer.Serialize(new { previous, newItem = changes });
        db.Audits.Add(audit);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }
    private Task<bool> AuthorizedAsync(AuditLog audit, CancellationToken cancellationToken)
    {
        return db.Set<PlatformUserPermission>().AnyAsync(x => x.UserId == audit.UserId && x.User.Active && x.User.MfaEnabled && x.Active && x.Code == PlatformPermissions.PaymentsConfigure && (x.ExpiresAt == null || x.ExpiresAt > DateTime.UtcNow), cancellationToken);
    }
}