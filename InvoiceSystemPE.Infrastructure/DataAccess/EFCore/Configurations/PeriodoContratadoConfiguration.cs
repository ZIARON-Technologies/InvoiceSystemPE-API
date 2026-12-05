using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones del período contratado y de su pago de origen.</summary>
public sealed class PeriodoContratadoConfiguration : IEntityTypeConfiguration<PeriodoContratado>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PeriodoContratado> builder)
    {
        builder.ToTable("PeriodoContratado");
        builder.Property(x => x.CodigoPlan).HasMaxLength(30).IsRequired();
        builder.Property(x => x.NombrePlan).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Moneda).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Importe).HasPrecision(18, 2);
        builder.Property(x => x.ValorParaCredito).HasPrecision(18, 2);
        builder.Property(x => x.PrecioReferenciaCiclo).HasPrecision(18, 2);
        builder.HasOne(x => x.PagoVerificado).WithMany().HasForeignKey(x => x.PagoVerificadoId);
        builder.HasOne(x => x.PropuestaPersonalizada).WithMany().HasForeignKey(x => x.PropuestaPersonalizadaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.VoucherTransferencia).WithMany().HasForeignKey(x => x.VoucherTransferenciaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.OrdenCambioSinCobro).WithMany().HasForeignKey(x => x.OrdenCambioSinCobroId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Suscripcion).WithOne(x => x.PeriodoContratado).HasForeignKey<PeriodoContratado>(x => x.SuscripcionId);
        builder.HasOne(x => x.Cuenta).WithMany().HasForeignKey(x => x.CuentaId);
        builder.HasIndex(x => x.PagoVerificadoId).IsUnique();
        builder.HasIndex(x => x.VoucherTransferenciaId).IsUnique();
        builder.HasIndex(x => x.OrdenCambioSinCobroId).IsUnique();
        builder.HasIndex(x => x.SuscripcionId).IsUnique();
        builder.HasIndex(x => new { x.CuentaId, x.Inicio });
        builder.ToTable(t => t.HasCheckConstraint("CK_PeriodoContratado_Origen", "([PagoVerificadoId] IS NOT NULL AND [VoucherTransferenciaId] IS NULL AND [OrdenCambioSinCobroId] IS NULL) OR ([PagoVerificadoId] IS NULL AND [VoucherTransferenciaId] IS NOT NULL AND [OrdenCambioSinCobroId] IS NULL) OR ([PagoVerificadoId] IS NULL AND [VoucherTransferenciaId] IS NULL AND [OrdenCambioSinCobroId] IS NOT NULL AND [Importe] = 0)"));
    }
}