using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class UbigeoConfiguration : IEntityTypeConfiguration<Ubigeo>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Ubigeo> builder)
    {
        builder.ToTable("Ubigeo");
        builder.HasKey(x => x.Codigo);
        builder.Property(x => x.Codigo).CodigoFijo(6);
        builder.Property(x => x.Departamento).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Provincia).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Distrito).HasMaxLength(60).IsRequired();
    }
}