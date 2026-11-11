using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ProductoSunatConfiguration : IEntityTypeConfiguration<ProductoSunatEntity>
{
    public void Configure(EntityTypeBuilder<ProductoSunatEntity> builder)
    {
        builder.ToTable("ProductoSunat");
        builder.Property(x => x.Codigo).CodigoFijo(8);
        builder.Property(x => x.Descripcion).HasMaxLength(300).IsRequired();
        builder.HasIndex(x => x.Codigo).IsUnique();
    }
}
