using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restringe las condiciones e historial de renovaciones autorizadas.</summary>
public sealed class RenewalAuthorizationConfiguration : IEntityTypeConfiguration<RenewalAuthorization>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<RenewalAuthorization> builder)
    {
        builder.ToTable("RenewalAuthorization", "Platform");
        builder.Property(x => x.PlanCode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.TermsVersion).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TermsTextUtf8).HasColumnType("varbinary(max)");
        builder.Property(x => x.ConditionFingerprint).HasMaxLength(64);
        builder.Property(x => x.TermsUrl).HasMaxLength(2048);
        builder.Property(x => x.MaxAmount).HasPrecision(18, 2);
        builder.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PaymentCard).WithMany().HasForeignKey(x => x.PaymentCardId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.SubscriptionPeriod).WithMany().HasForeignKey(x => x.SubscriptionPeriodId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => x.AccountId).IsUnique().HasFilter("[RevokedAt] IS NULL");
        builder.ToTable(t => t.HasCheckConstraint("CK_RenewalAuthorization_Amount", "[MaxAmount] > 0"));
    }
}