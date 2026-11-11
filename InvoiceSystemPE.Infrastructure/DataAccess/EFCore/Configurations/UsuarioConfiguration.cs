using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<UsuarioEntity>
{
    public void Configure(EntityTypeBuilder<UsuarioEntity> builder)
    {
        builder.ToTable("Usuario");
        builder.Property(x => x.Correo).HasMaxLength(254).IsRequired();
        builder.Property(x => x.Nombres).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Apellidos).HasMaxLength(80).IsRequired();
        builder.Property(x => x.PasswordHash).Ascii(200).IsRequired();
        builder.HasIndex(x => x.Correo).IsUnique();
        builder.HasIndex(x => x.IdPublico).IsUnique();
    }
}
