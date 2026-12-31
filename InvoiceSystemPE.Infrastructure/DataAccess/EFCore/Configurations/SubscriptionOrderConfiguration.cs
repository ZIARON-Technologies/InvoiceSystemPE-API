using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de persistencia de una solicitud comercial.</summary>
public sealed class SubscriptionOrderConfiguration : IEntityTypeConfiguration<SubscriptionOrder>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<SubscriptionOrder> builder)
    {
        builder.ToTable("SubscriptionOrder", "Platform");
        builder.Property(x => x.PlanCode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.PlanName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Cycle).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.ProposedCredit).HasPrecision(18, 2);
        builder.Property(x => x.PromoDiscount).HasPrecision(18, 2);
        builder.Property(x => x.ProposedCost).HasPrecision(18, 2);
        builder.Property(x => x.ProposedPeriodPrice).HasPrecision(18, 2);
        builder.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId);
        builder.HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.PlanId);
        builder.HasOne(x => x.CustomProposal).WithMany().HasForeignKey(x => x.CustomProposalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => new { x.AccountId, x.IdempotencyKey }).IsUnique();
    }
}