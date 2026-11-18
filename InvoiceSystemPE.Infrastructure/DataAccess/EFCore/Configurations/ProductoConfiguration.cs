using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable("Producto");
        builder.Property(x => x.Codigo).Ascii(30).IsRequired();
        builder.Property(x => x.Descripcion).HasMaxLength(500).IsRequired();
        builder.Property(x => x.UnidadMedida).Ascii(3).IsRequired();
        builder.Property(x => x.PrecioUnitario).Unitario();
        builder.Property(x => x.Moneda).CodigoFijo(3);
        builder.Property(x => x.TipoAfectacionIgv).CodigoFijo(2);
        builder.Property(x => x.CodigoProductoSunat).Ascii(8);
        builder.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId);
        builder.HasIndex(x => new { x.EmpresaId, x.Codigo }).IsUnique();
        builder.HasIndex(x => x.IdPublico).IsUnique();
    }
}