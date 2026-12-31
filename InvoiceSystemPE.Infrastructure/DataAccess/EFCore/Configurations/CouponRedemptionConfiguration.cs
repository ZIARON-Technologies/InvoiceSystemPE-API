using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Índices y restricciones de reservas promocionales.</summary>
public sealed class CouponRedemptionConfiguration : IEntityTypeConfiguration<CouponRedemption>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<CouponRedemption> builder)
    {
        builder.ToTable("CouponRedemption", "Platform");
        builder.Property(x => x.Percentage).HasPrecision(5, 2);
        builder.Property(x => x.Discount).HasPrecision(18, 2);
        builder.HasIndex(x => x.OrderId).IsUnique();
        builder.HasIndex(x => new { x.CouponId, x.Status, x.ReservationExpiresAt });
        builder.HasOne(x => x.Coupon).WithMany().HasForeignKey(x => x.CouponId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_CouponRedemption_Rules", "[Status] IN (1,2,3) AND [Percentage] > 0 AND [Percentage] <= 100 AND [Discount] >= 0"));
    }
}