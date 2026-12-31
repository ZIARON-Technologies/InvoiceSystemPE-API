using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Catalog.SunatProduct</c> (entidad <see cref="SunatProduct"/>).
/// </summary>
public class SunatProductConfiguration : IEntityTypeConfiguration<SunatProduct>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<SunatProduct> builder)
    {
        builder.ToTable("SunatProduct", "Catalog");
        builder.Property(x => x.Code).FixedCode(8);
        builder.Property(x => x.Description).HasMaxLength(300).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
    }
}