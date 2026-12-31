using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Persistencia y unicidad de una verificación de pago por intento.</summary>
public sealed class VerifiedPaymentConfiguration : IEntityTypeConfiguration<VerifiedPayment>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<VerifiedPayment> builder)
    {
        builder.ToTable("VerifiedPayment", "Platform");
        builder.Property(x => x.ProviderReference).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.HasOne(x => x.PaymentAttempt).WithMany().HasForeignKey(x => x.PaymentAttemptId);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => x.PaymentAttemptId).IsUnique();
        builder.HasIndex(x => x.ProviderReference).IsUnique();
    }
}