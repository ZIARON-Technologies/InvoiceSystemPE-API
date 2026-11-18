using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ComprobanteCuotaConfiguration : IEntityTypeConfiguration<ComprobanteCuota>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<ComprobanteCuota> builder)
    {
        builder.ToTable("ComprobanteCuota");
        builder.HasOne(x => x.Comprobante).WithMany(x => x.Cuotas).HasForeignKey(x => x.ComprobanteId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.ComprobanteId, x.Numero }).IsUnique();
    }
}