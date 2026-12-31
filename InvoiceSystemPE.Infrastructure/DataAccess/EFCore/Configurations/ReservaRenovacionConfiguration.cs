using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restringe una reserva de renovación por período original.</summary>
public sealed class ReservaRenovacionConfiguration : IEntityTypeConfiguration<ReservaRenovacion>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ReservaRenovacion> builder)
    {
        builder.ToTable("ReservaRenovacion");
        builder.Property(x => x.PrecioPeriodo).HasPrecision(18, 2);
        builder.Property(x => x.Descuento).HasPrecision(18, 2);
        builder.Property(x => x.Importe).HasPrecision(18, 2);
        builder.HasOne(x => x.Cuenta).WithMany().HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.AutorizacionRenovacion).WithMany().HasForeignKey(x => x.AutorizacionRenovacionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PeriodoOrigen).WithMany().HasForeignKey(x => x.PeriodoOrigenId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.IntentoPago).WithMany().HasForeignKey(x => x.IntentoPagoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => x.PeriodoOrigenId).IsUnique();
        builder.HasIndex(x => x.IntentoPagoId).IsUnique().HasFilter("[IntentoPagoId] IS NOT NULL");
        builder.ToTable(t => t.HasCheckConstraint("CK_ReservaRenovacion_Importes", "[PrecioPeriodo] > 0 AND [Descuento] >= 0 AND [Importe] >= 0 AND [Importe] = [PrecioPeriodo] - [Descuento] AND [FinPropuesto] > [InicioPropuesto]"));
    }
}