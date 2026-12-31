using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Catalog.SunatCatalogItem</c> (entidad <see cref="SunatCatalogItem"/>).
/// </summary>
public class SunatCatalogItemConfiguration : IEntityTypeConfiguration<SunatCatalogItem>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<SunatCatalogItem> builder)
    {
        builder.ToTable("SunatCatalogItem", "Catalog");
        builder.Property(x => x.Code).Ascii(10).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Extras).HasMaxLength(1000);
        builder.HasOne(x => x.Catalog).WithMany(x => x.Items).HasForeignKey(x => x.CatalogId);
        builder.HasIndex(x => new { x.CatalogId, x.Code }).IsUnique();
    }
}