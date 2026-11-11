using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ComprobanteCuotaConfiguration : IEntityTypeConfiguration<ComprobanteCuotaEntity>
{
    public void Configure(EntityTypeBuilder<ComprobanteCuotaEntity> builder)
    {
        builder.ToTable("ComprobanteCuota");
        builder.HasOne(x => x.Comprobante).WithMany(x => x.Cuotas).HasForeignKey(x => x.ComprobanteId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.ComprobanteId, x.Numero }).IsUnique();
    }
}
