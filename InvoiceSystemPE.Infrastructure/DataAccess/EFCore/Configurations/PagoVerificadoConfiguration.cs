using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Persistencia y unicidad de una verificación de pago por intento.</summary>
public sealed class PagoVerificadoConfiguration : IEntityTypeConfiguration<PagoVerificado>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PagoVerificado> builder)
    {
        builder.ToTable("PagoVerificado");
        builder.Property(x => x.ReferenciaProveedor).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Moneda).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Importe).HasPrecision(18, 2);
        builder.HasOne(x => x.IntentoPago).WithMany().HasForeignKey(x => x.IntentoPagoId);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => x.IntentoPagoId).IsUnique();
        builder.HasIndex(x => x.ReferenciaProveedor).IsUnique();
    }
}