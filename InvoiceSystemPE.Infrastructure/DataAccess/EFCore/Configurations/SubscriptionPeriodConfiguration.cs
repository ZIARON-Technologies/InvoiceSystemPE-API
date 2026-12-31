using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones del período contratado y de su pago de origen.</summary>
public sealed class SubscriptionPeriodConfiguration : IEntityTypeConfiguration<SubscriptionPeriod>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<SubscriptionPeriod> builder)
    {
        builder.ToTable("SubscriptionPeriod", "Platform");
        builder.Property(x => x.PlanCode).HasMaxLength(30).IsRequired();
        builder.Property(x => x.PlanName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.ValueForCredit).HasPrecision(18, 2);
        builder.Property(x => x.CycleReferencePrice).HasPrecision(18, 2);
        builder.HasOne(x => x.VerifiedPayment).WithMany().HasForeignKey(x => x.VerifiedPaymentId);
        builder.HasOne(x => x.CustomProposal).WithMany().HasForeignKey(x => x.CustomProposalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TransferVoucher).WithMany().HasForeignKey(x => x.TransferVoucherId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ChangeOrderWithoutCharge).WithMany().HasForeignKey(x => x.ChangeOrderWithoutChargeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Subscription).WithOne(x => x.SubscriptionPeriod).HasForeignKey<SubscriptionPeriod>(x => x.SubscriptionId);
        builder.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId);
        builder.HasIndex(x => x.VerifiedPaymentId).IsUnique();
        builder.HasIndex(x => x.TransferVoucherId).IsUnique();
        builder.HasIndex(x => x.ChangeOrderWithoutChargeId).IsUnique();
        builder.HasIndex(x => x.SubscriptionId).IsUnique();
        builder.HasIndex(x => new { x.AccountId, x.Start });
        builder.ToTable(t => t.HasCheckConstraint("CK_SubscriptionPeriod_Source", "([VerifiedPaymentId] IS NOT NULL AND [TransferVoucherId] IS NULL AND [ChangeOrderWithoutChargeId] IS NULL) OR ([VerifiedPaymentId] IS NULL AND [TransferVoucherId] IS NOT NULL AND [ChangeOrderWithoutChargeId] IS NULL) OR ([VerifiedPaymentId] IS NULL AND [TransferVoucherId] IS NULL AND [ChangeOrderWithoutChargeId] IS NOT NULL AND [Amount] = 0)"));
    }
}