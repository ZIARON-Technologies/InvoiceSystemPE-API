using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de propuestas personalizadas.</summary>
public sealed class PropuestaPlanPersonalizadoConfiguration : IEntityTypeConfiguration<PropuestaPlanPersonalizado>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PropuestaPlanPersonalizado> builder)
    {
        builder.ToTable("PropuestaPlanPersonalizado");
        builder.Property(x => x.Precio).HasPrecision(18, 2);
        builder.Property(x => x.PrecioRenovacion).HasPrecision(18, 2);
        builder.Property(x => x.CodigoPlanBase).HasMaxLength(20).IsRequired();
        builder.Property(x => x.NombrePlanBase).HasMaxLength(60).IsRequired();
        builder.HasOne(x => x.PlanBase).WithMany().HasForeignKey(x => x.PlanBaseId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Moneda).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Condiciones).HasMaxLength(2000).IsRequired();
        builder.HasOne(x => x.Solicitud).WithMany(x => x.Propuestas).HasForeignKey(x => x.SolicitudId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => new { x.SolicitudId, x.Version }).IsUnique();
        builder.HasIndex(x => x.SolicitudId).IsUnique().HasFilter("[ReemplazadaEl] IS NULL");
        builder.ToTable(t => t.HasCheckConstraint("CK_PropuestaPlanPersonalizado_Limites", "[Precio] >= 0 AND ([PrecioRenovacion] IS NULL OR [PrecioRenovacion] > 0) AND ([MaxEmpresas] IS NULL OR [MaxEmpresas] > 0) AND ([MaxUsuarios] IS NULL OR [MaxUsuarios] > 0) AND ([MaxComprobantes] IS NULL OR [MaxComprobantes] > 0)"));
    }
}