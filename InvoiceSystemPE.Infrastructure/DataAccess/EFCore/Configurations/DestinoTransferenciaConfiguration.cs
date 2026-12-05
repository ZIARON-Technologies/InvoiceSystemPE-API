using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de destinos bancarios de la plataforma.</summary>
public sealed class DestinoTransferenciaConfiguration : IEntityTypeConfiguration<DestinoTransferencia>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DestinoTransferencia> builder)
    {
        builder.ToTable("DestinoTransferencia");
        builder.Property(x => x.Entidad).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Titular).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Moneda).HasMaxLength(3).IsRequired();
        builder.Property(x => x.NumeroCuenta).HasMaxLength(34).IsRequired();
        builder.Property(x => x.Cci).HasMaxLength(34);
        builder.Property(x => x.Activo).IsConcurrencyToken();
        builder.HasOne(x => x.EntidadFinanciera).WithMany().HasForeignKey(x => x.EntidadFinancieraId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.IdPublico).IsUnique();
    }
}