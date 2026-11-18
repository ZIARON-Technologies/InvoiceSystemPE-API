using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ComunicacionBajaConfiguration : IEntityTypeConfiguration<ComunicacionBaja>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<ComunicacionBaja> builder)
    {
        builder.ToTable("ComunicacionBaja");
        builder.Property(x => x.Identificador).Ascii(20).IsRequired();
        builder.Property(x => x.Ticket).Ascii(50);
        builder.Property(x => x.SunatCodigo).Ascii(10);
        builder.Property(x => x.SunatMensaje).HasMaxLength(1000);
        builder.Property(x => x.RutaXml).HasMaxLength(300);
        builder.Property(x => x.RutaCdr).HasMaxLength(300);
        builder.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId);
        builder.HasIndex(x => new { x.EmpresaId, x.Identificador }).IsUnique();
        builder.HasIndex(x => new { x.Estado, x.ProximoIntento });
    }
}