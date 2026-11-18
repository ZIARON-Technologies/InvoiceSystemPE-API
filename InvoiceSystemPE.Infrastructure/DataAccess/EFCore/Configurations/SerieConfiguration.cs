using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class SerieConfiguration : IEntityTypeConfiguration<Serie>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Serie> builder)
    {
        builder.ToTable("Serie");
        builder.Property(x => x.TipoDocumento).CodigoFijo(2);
        builder.Property(x => x.Codigo).CodigoFijo(4);
        builder.Property(x => x.RowVersion).IsRowVersion().IsRequired();
        builder.HasOne(x => x.Empresa).WithMany(x => x.Series).HasForeignKey(x => x.EmpresaId);
        builder.HasIndex(x => new { x.EmpresaId, x.TipoDocumento, x.Codigo }).IsUnique();
    }
}