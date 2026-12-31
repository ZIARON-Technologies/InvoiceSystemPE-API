using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de los vouchers privados de transferencia.</summary>
public sealed class TransferVoucherConfiguration : IEntityTypeConfiguration<TransferVoucher>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<TransferVoucher> builder)
    {
        builder.ToTable("TransferVoucher", "Platform");
        builder.Property(x => x.Path).HasMaxLength(200).IsRequired();
        builder.Property(x => x.HashSha256).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ResolutionReason).HasMaxLength(500);
        builder.Property(x => x.BankReferenceHash).HasMaxLength(64);
        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.SubscriptionOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.FinancialInstitution).WithMany().HasForeignKey(x => x.FinancialInstitutionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TransferDestination).WithMany().HasForeignKey(x => x.TransferDestinationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => x.SubscriptionOrderId).IsUnique();
        builder.HasIndex(x => x.BankReferenceHash).IsUnique().HasFilter("[BankReferenceHash] IS NOT NULL");
        builder.HasIndex(x => new { x.AccountId, x.ReviewPending });
    }
}