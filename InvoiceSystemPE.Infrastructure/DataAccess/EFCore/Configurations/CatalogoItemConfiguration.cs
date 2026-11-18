using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class CatalogoItemConfiguration : IEntityTypeConfiguration<CatalogoItem>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<CatalogoItem> builder)
    {
        builder.ToTable("CatalogoItem");
        builder.Property(x => x.Codigo).Ascii(10).IsRequired();
        builder.Property(x => x.Descripcion).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Extras).HasMaxLength(1000);
        builder.HasOne(x => x.Catalogo).WithMany(x => x.Items).HasForeignKey(x => x.CatalogoId);
        builder.HasIndex(x => new { x.CatalogoId, x.Codigo }).IsUnique();
    }
}