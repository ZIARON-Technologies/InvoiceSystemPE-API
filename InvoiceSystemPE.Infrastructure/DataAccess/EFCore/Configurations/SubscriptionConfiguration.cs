using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Platform.Subscription</c> (entidad <see cref="Subscription"/>).
/// </summary>
public class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("Subscription", "Platform");
        builder.HasOne(x => x.Account).WithMany(x => x.Subscriptions).HasForeignKey(x => x.AccountId);
        builder.HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.PlanId);
        builder.HasIndex(x => new { x.AccountId, x.Status });
    }
}