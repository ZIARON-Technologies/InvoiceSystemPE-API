using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ProductoSunatConfiguration : IEntityTypeConfiguration<ProductoSunat>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<ProductoSunat> builder)
    {
        builder.ToTable("ProductoSunat");
        builder.Property(x => x.Codigo).CodigoFijo(8);
        builder.Property(x => x.Descripcion).HasMaxLength(300).IsRequired();
        builder.HasIndex(x => x.Codigo).IsUnique();
    }
}