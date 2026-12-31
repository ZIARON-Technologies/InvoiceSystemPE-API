using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones del registro de tarjetas tokenizadas.</summary>
public sealed class PaymentCardConfiguration : IEntityTypeConfiguration<PaymentCard>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<PaymentCard> builder)
    {
        builder.ToTable("PaymentCard", "Platform");
        builder.Property(x => x.TermsVersion).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TermsTextUtf8).HasColumnType("varbinary(max)");
        builder.Property(x => x.ConditionFingerprint).HasMaxLength(64);
        builder.Property(x => x.TermsUrl).HasMaxLength(2048);
        builder.Property(x => x.ProtectedCustomer).HasMaxLength(1024);
        builder.Property(x => x.ProtectedCard).HasMaxLength(1024);
        builder.Property(x => x.Brand).HasMaxLength(40);
        builder.Property(x => x.LastFour).HasMaxLength(4);
        builder.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => new { x.AccountId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.AccountId, x.Status });
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_PaymentCard_Status", "[Status] IN (1, 2, 3, 4)");
            t.HasCheckConstraint("CK_PaymentCard_Active", "[Status] <> 2 OR ([ProtectedCustomer] IS NOT NULL AND [ProtectedCard] IS NOT NULL AND [Brand] IS NOT NULL AND [LastFour] IS NOT NULL AND LEN([LastFour]) = 4 AND [LastFour] NOT LIKE '%[^0-9]%')");
        });
    }
}