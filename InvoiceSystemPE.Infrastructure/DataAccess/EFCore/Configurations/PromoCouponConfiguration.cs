using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones del catálogo de cupones promocionales.</summary>
public sealed class PromoCouponConfiguration : IEntityTypeConfiguration<PromoCoupon>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<PromoCoupon> builder)
    {
        builder.ToTable("PromoCoupon", "Platform");
        builder.Property(x => x.Code).HasMaxLength(40).IsUnicode(false).IsRequired();
        builder.Property(x => x.Percentage).HasPrecision(5, 2);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_PromoCoupon_Rules", "[Percentage] > 0 AND [Percentage] <= 100 AND ([ValidUntil] IS NULL OR [ValidUntil] > [ValidFrom]) AND ([DurationDays] IS NULL OR [DurationDays] > 0) AND ([DurationMonths] IS NULL OR [DurationMonths] > 0) AND ([DurationDays] IS NULL OR [DurationMonths] IS NULL) AND ([MaxUses] IS NULL OR [MaxUses] > 0)"));
    }
}