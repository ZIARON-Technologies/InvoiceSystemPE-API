using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Anticipos descontados en una factura final.
/// </summary>
public class ComprobanteAnticipoConfiguration : IEntityTypeConfiguration<ComprobanteAnticipo>
{
    /// <summary>
    /// Configura la tabla ComprobanteAnticipo.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<ComprobanteAnticipo> builder)
    {
        builder.ToTable("ComprobanteAnticipo");
        builder.Property(x => x.TipoDocumento).CodigoFijo(2);
        builder.Property(x => x.SerieNumero).Ascii(13).IsRequired();
        builder.Property(x => x.Total).HasPrecision(18, 2);
        builder.Property(x => x.Gravado).HasPrecision(18, 2);
        builder.Property(x => x.Exonerado).HasPrecision(18, 2);
        builder.Property(x => x.Inafecto).HasPrecision(18, 2);
        builder.HasOne(x => x.Comprobante).WithMany(x => x.Anticipos).HasForeignKey(x => x.ComprobanteId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Anticipo).WithMany().HasForeignKey(x => x.AnticipoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ComprobanteId, x.Orden }).IsUnique();
        builder.HasIndex(x => x.AnticipoId);
    }
}