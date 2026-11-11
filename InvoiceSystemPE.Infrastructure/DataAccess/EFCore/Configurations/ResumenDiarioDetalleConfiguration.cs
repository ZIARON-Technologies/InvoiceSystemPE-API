using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ResumenDiarioDetalleConfiguration : IEntityTypeConfiguration<ResumenDiarioDetalleEntity>
{
    public void Configure(EntityTypeBuilder<ResumenDiarioDetalleEntity> builder)
    {
        builder.ToTable("ResumenDiarioDetalle");
        builder.HasOne(x => x.ResumenDiario).WithMany(x => x.Detalles).HasForeignKey(x => x.ResumenDiarioId);
        builder.HasOne(x => x.Comprobante).WithMany().HasForeignKey(x => x.ComprobanteId);
        builder.HasIndex(x => new { x.ResumenDiarioId, x.ComprobanteId }).IsUnique();
    }
}
