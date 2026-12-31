using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de la reserva de preparación de pago.</summary>
public sealed class PaymentAttemptConfiguration : IEntityTypeConfiguration<PaymentAttempt>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<PaymentAttempt> builder)
    {
        builder.ToTable("PaymentAttempt", "Platform");
        builder.Property(x => x.ProviderReference).HasMaxLength(100);
        builder.Property(x => x.AuthenticationFingerprint).Ascii(64);
        builder.Property(x => x.Method).HasDefaultValue(PaymentAttemptMethod.Order).HasSentinel((PaymentAttemptMethod)0);
        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.SubscriptionOrderId);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => x.SubscriptionOrderId).IsUnique();
        builder.HasIndex(x => x.ProviderReference).IsUnique().HasFilter("[ProviderReference] IS NOT NULL");
    }
}