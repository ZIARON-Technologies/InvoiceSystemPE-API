using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Catalog.SunatCatalog</c> (entidad <see cref="SunatCatalog"/>).
/// </summary>
public class SunatCatalogConfiguration : IEntityTypeConfiguration<SunatCatalog>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<SunatCatalog> builder)
    {
        builder.ToTable("SunatCatalog", "Catalog");
        builder.Property(x => x.Number).Ascii(5).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => x.Number).IsUnique();
    }
}