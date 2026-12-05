using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones del catálogo de cupones promocionales.</summary>
public sealed class CuponPromocionalConfiguration : IEntityTypeConfiguration<CuponPromocional>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CuponPromocional> builder)
    {
        builder.ToTable("CuponPromocional");
        builder.Property(x => x.Codigo).HasMaxLength(40).IsUnicode(false).IsRequired();
        builder.Property(x => x.Porcentaje).HasPrecision(5, 2);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Cuenta).WithMany().HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_CuponPromocional_Reglas", "[Porcentaje] > 0 AND [Porcentaje] <= 100 AND ([VigenteHasta] IS NULL OR [VigenteHasta] > [VigenteDesde]) AND ([DuracionDias] IS NULL OR [DuracionDias] > 0) AND ([DuracionMeses] IS NULL OR [DuracionMeses] > 0) AND ([DuracionDias] IS NULL OR [DuracionMeses] IS NULL) AND ([MaxUsos] IS NULL OR [MaxUsos] > 0)"));
    }
}