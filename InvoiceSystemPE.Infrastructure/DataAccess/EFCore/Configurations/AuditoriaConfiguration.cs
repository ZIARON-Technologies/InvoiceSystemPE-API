using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class AuditoriaConfiguration : IEntityTypeConfiguration<AuditoriaEntity>
{
    public void Configure(EntityTypeBuilder<AuditoriaEntity> builder)
    {
        builder.ToTable("Auditoria");
        builder.Property(x => x.Accion).Ascii(80).IsRequired();
        builder.Property(x => x.Entidad).Ascii(80);
        builder.Property(x => x.EntidadId).Ascii(50);
        builder.Property(x => x.Ip).Ascii(45);
        builder.HasIndex(x => new { x.CuentaId, x.Fecha });
        builder.HasIndex(x => new { x.EmpresaId, x.Fecha });
    }
}
