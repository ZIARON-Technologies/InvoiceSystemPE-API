using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Catalog.SunatResponseCode</c> (entidad <see cref="SunatResponseCode"/>).
/// </summary>
public class SunatResponseCodeConfiguration : IEntityTypeConfiguration<SunatResponseCode>
{
    /// <summary>
    /// Configura la tabla <c>Catalog.SunatResponseCode</c>: código único de cuatro dígitos y descripción oficial.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<SunatResponseCode> builder)
    {
        builder.ToTable("SunatResponseCode", "Catalog");
        builder.Property(x => x.Code).FixedCode(4);
        builder.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
    }
}