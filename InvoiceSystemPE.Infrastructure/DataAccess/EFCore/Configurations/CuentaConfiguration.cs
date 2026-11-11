using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class CuentaConfiguration : IEntityTypeConfiguration<CuentaEntity>
{
    public void Configure(EntityTypeBuilder<CuentaEntity> builder)
    {
        builder.ToTable("Cuenta");
        builder.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(x => x.CorreoContacto).HasMaxLength(254).IsRequired();
        builder.Property(x => x.Telefono).Ascii(20);
        builder.HasIndex(x => x.IdPublico).IsUnique();
    }
}
