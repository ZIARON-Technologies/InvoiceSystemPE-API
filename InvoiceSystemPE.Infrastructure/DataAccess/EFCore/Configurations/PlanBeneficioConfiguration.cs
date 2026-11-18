using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Configuración y textos semilla de los beneficios comerciales.</summary>
public sealed class PlanBeneficioConfiguration : IEntityTypeConfiguration<PlanBeneficio>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlanBeneficio> builder)
    {
        builder.ToTable("PlanBeneficio");
        builder.Property(x => x.Texto).Ascii(160).IsRequired();
        builder.HasOne(x => x.Plan).WithMany(x => x.Beneficios).HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
        builder.HasData(
            new PlanBeneficio { Id = 1, PlanId = 1, Orden = 1, Texto = "30 días para conocer el sistema" },
            new PlanBeneficio { Id = 2, PlanId = 1, Orden = 2, Texto = "Hasta 3 empresas, 2 usuarios y 100 comprobantes" },
            new PlanBeneficio { Id = 3, PlanId = 1, Orden = 3, Texto = "Todas las pantallas del panel" },
            new PlanBeneficio { Id = 4, PlanId = 2, Orden = 1, Texto = "1 empresa y 1,000 comprobantes por mes" },
            new PlanBeneficio { Id = 5, PlanId = 2, Orden = 2, Texto = "Facturas, boletas y notas electrónicas" },
            new PlanBeneficio { Id = 6, PlanId = 2, Orden = 3, Texto = "PDF, XML, CDR, clientes y reportes" },
            new PlanBeneficio { Id = 7, PlanId = 3, Orden = 1, Texto = "1 empresa y 1,500 comprobantes por mes" },
            new PlanBeneficio { Id = 8, PlanId = 3, Orden = 2, Texto = "API pública para integrar tu sistema" },
            new PlanBeneficio { Id = 9, PlanId = 3, Orden = 3, Texto = "Hasta 5 usuarios" },
            new PlanBeneficio { Id = 10, PlanId = 4, Orden = 1, Texto = "Hasta 5 empresas y 5,000 comprobantes" },
            new PlanBeneficio { Id = 11, PlanId = 4, Orden = 2, Texto = "Panel central para estudios contables" },
            new PlanBeneficio { Id = 12, PlanId = 4, Orden = 3, Texto = "API pública y hasta 15 usuarios" });
    }
}