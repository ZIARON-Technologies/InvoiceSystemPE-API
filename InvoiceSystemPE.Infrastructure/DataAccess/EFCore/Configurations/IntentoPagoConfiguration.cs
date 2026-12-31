using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de la reserva de preparación de pago.</summary>
public sealed class IntentoPagoConfiguration : IEntityTypeConfiguration<IntentoPago>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<IntentoPago> builder)
    {
        builder.ToTable("IntentoPago");
        builder.Property(x => x.ReferenciaProveedor).HasMaxLength(100);
        builder.Property(x => x.HuellaAutenticacion).Ascii(64);
        builder.Property(x => x.Medio).HasDefaultValue(MedioIntentoPago.Orden).HasSentinel((MedioIntentoPago)0);
        builder.HasOne(x => x.Orden).WithMany().HasForeignKey(x => x.OrdenContratacionId);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => x.OrdenContratacionId).IsUnique();
        builder.HasIndex(x => x.ReferenciaProveedor).IsUnique().HasFilter("[ReferenciaProveedor] IS NOT NULL");
    }
}