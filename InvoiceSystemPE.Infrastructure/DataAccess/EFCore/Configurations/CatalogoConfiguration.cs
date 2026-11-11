using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class CatalogoConfiguration : IEntityTypeConfiguration<CatalogoEntity>
{
    public void Configure(EntityTypeBuilder<CatalogoEntity> builder)
    {
        builder.ToTable("Catalogo");
        builder.Property(x => x.Numero).Ascii(5).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => x.Numero).IsUnique();
    }
}
