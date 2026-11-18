using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ComprobanteItemConfiguration : IEntityTypeConfiguration<ComprobanteItem>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<ComprobanteItem> builder)
    {
        builder.ToTable("ComprobanteItem");
        builder.Property(x => x.Codigo).Ascii(30);
        builder.Property(x => x.Descripcion).HasMaxLength(500).IsRequired();
        builder.Property(x => x.UnidadMedida).Ascii(3).IsRequired();
        builder.Property(x => x.CodigoProductoSunat).Ascii(8);
        builder.Property(x => x.Cantidad).Unitario();
        builder.Property(x => x.ValorUnitario).Unitario();
        builder.Property(x => x.PrecioUnitario).Unitario();
        builder.Property(x => x.TipoAfectacionIgv).CodigoFijo(2);
        builder.Property(x => x.PorcentajeIgv).HasPrecision(5, 2);
        builder.HasOne(x => x.Comprobante).WithMany(x => x.Items).HasForeignKey(x => x.ComprobanteId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Producto).WithMany().HasForeignKey(x => x.ProductoId);
        builder.HasIndex(x => new { x.ComprobanteId, x.Orden }).IsUnique();
    }
}