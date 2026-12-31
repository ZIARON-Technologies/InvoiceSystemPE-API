using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Catalog.Ubigeo</c> (entidad <see cref="Ubigeo"/>).
/// </summary>
public class UbigeoConfiguration : IEntityTypeConfiguration<Ubigeo>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Ubigeo> builder)
    {
        builder.ToTable("Ubigeo", "Catalog");
        builder.HasKey(x => x.Code);
        builder.Property(x => x.Code).FixedCode(6);
        builder.Property(x => x.Department).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Province).HasMaxLength(60).IsRequired();
        builder.Property(x => x.District).HasMaxLength(60).IsRequired();
    }
}