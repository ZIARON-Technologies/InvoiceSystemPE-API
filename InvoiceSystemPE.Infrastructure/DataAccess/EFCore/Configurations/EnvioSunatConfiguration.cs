using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class EnvioSunatConfiguration : IEntityTypeConfiguration<EnvioSunat>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<EnvioSunat> builder)
    {
        builder.ToTable("EnvioSunat");
        builder.Property(x => x.Codigo).Ascii(10);
        builder.Property(x => x.Mensaje).HasMaxLength(1000);
        builder.HasOne(x => x.Comprobante).WithMany().HasForeignKey(x => x.ComprobanteId);
        builder.HasOne(x => x.ResumenDiario).WithMany().HasForeignKey(x => x.ResumenDiarioId);
        builder.HasOne(x => x.ComunicacionBaja).WithMany().HasForeignKey(x => x.ComunicacionBajaId);
        builder.HasIndex(x => x.ComprobanteId);
        builder.HasIndex(x => new { x.EmpresaId, x.Fecha });
    }
}