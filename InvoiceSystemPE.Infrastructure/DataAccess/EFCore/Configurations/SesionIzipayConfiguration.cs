using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restringe la correlación de sesiones de Izipay a un intento y una operación únicos.</summary>
public sealed class SesionIzipayConfiguration : IEntityTypeConfiguration<SesionIzipay>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SesionIzipay> builder)
    {
        builder.ToTable("SesionIzipay");
        builder.Property(x => x.Transaccion).HasMaxLength(40).IsUnicode(false).IsRequired();
        builder.Property(x => x.NumeroOrden).HasMaxLength(15).IsUnicode(false).IsRequired();
        builder.HasIndex(x => x.Transaccion).IsUnique();
        builder.HasIndex(x => x.NumeroOrden).IsUnique();
        builder.HasOne(x => x.IntentoPago).WithOne(x => x.SesionIzipay).HasForeignKey<SesionIzipay>(x => x.IntentoPagoId).OnDelete(DeleteBehavior.Restrict);
    }
}