using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ComunicacionBajaDetalleConfiguration : IEntityTypeConfiguration<ComunicacionBajaDetalleEntity>
{
    public void Configure(EntityTypeBuilder<ComunicacionBajaDetalleEntity> builder)
    {
        builder.ToTable("ComunicacionBajaDetalle");
        builder.Property(x => x.Motivo).HasMaxLength(100).IsRequired();
        builder.HasOne(x => x.ComunicacionBaja).WithMany(x => x.Detalles).HasForeignKey(x => x.ComunicacionBajaId);
        builder.HasOne(x => x.Comprobante).WithMany().HasForeignKey(x => x.ComprobanteId);
        builder.HasIndex(x => new { x.ComunicacionBajaId, x.ComprobanteId }).IsUnique();
    }
}
