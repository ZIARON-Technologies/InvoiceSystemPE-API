using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de los vouchers privados de transferencia.</summary>
public sealed class VoucherTransferenciaConfiguration : IEntityTypeConfiguration<VoucherTransferencia>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<VoucherTransferencia> builder)
    {
        builder.ToTable("VoucherTransferencia");
        builder.Property(x => x.Ruta).HasMaxLength(200).IsRequired();
        builder.Property(x => x.HashSha256).HasMaxLength(64).IsRequired();
        builder.Property(x => x.TipoContenido).HasMaxLength(40).IsRequired();
        builder.Property(x => x.MotivoResolucion).HasMaxLength(500);
        builder.Property(x => x.HashReferenciaBancaria).HasMaxLength(64);
        builder.HasOne(x => x.Orden).WithMany().HasForeignKey(x => x.OrdenContratacionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Cuenta).WithMany().HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.EntidadFinanciera).WithMany().HasForeignKey(x => x.EntidadFinancieraId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.DestinoTransferencia).WithMany().HasForeignKey(x => x.DestinoTransferenciaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => x.OrdenContratacionId).IsUnique();
        builder.HasIndex(x => x.HashReferenciaBancaria).IsUnique().HasFilter("[HashReferenciaBancaria] IS NOT NULL");
        builder.HasIndex(x => new { x.CuentaId, x.PendienteRevision });
    }
}