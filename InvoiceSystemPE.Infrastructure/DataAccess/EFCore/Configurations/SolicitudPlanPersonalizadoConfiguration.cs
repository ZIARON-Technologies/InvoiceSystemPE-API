using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restringe las solicitudes comerciales por cuenta y clave de operación.</summary>
public sealed class SolicitudPlanPersonalizadoConfiguration : IEntityTypeConfiguration<SolicitudPlanPersonalizado>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SolicitudPlanPersonalizado> builder)
    {
        builder.ToTable("SolicitudPlanPersonalizado");
        builder.Property(x => x.Detalle).HasMaxLength(1000);
        builder.Property(x => x.MotivoCierre).HasMaxLength(500);
        builder.HasOne(x => x.Cuenta).WithMany().HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => new { x.CuentaId, x.ClaveIdempotencia }).IsUnique();
        builder.ToTable(t => t.HasCheckConstraint("CK_SolicitudPlanPersonalizado_Cantidades", "[Empresas] > 0 AND [Usuarios] > 0 AND [ComprobantesMensuales] > 0"));
    }
}