using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de persistencia de una solicitud comercial.</summary>
public sealed class OrdenContratacionConfiguration : IEntityTypeConfiguration<OrdenContratacion>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OrdenContratacion> builder)
    {
        builder.ToTable("OrdenContratacion");
        builder.Property(x => x.CodigoPlan).HasMaxLength(30).IsRequired();
        builder.Property(x => x.NombrePlan).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Ciclo).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Importe).HasPrecision(18, 2);
        builder.Property(x => x.CreditoPropuesto).HasPrecision(18, 2);
        builder.Property(x => x.DescuentoPromocional).HasPrecision(18, 2);
        builder.Property(x => x.CostoPropuesto).HasPrecision(18, 2);
        builder.Property(x => x.PrecioPeriodoPropuesto).HasPrecision(18, 2);
        builder.HasOne(x => x.Cuenta).WithMany().HasForeignKey(x => x.CuentaId);
        builder.HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.PlanId);
        builder.HasOne(x => x.PropuestaPersonalizada).WithMany().HasForeignKey(x => x.PropuestaPersonalizadaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => new { x.CuentaId, x.ClaveIdempotencia }).IsUnique();
    }
}