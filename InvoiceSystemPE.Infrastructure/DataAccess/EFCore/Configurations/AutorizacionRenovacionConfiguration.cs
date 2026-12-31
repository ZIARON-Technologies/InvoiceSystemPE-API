using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restringe las condiciones e historial de renovaciones autorizadas.</summary>
public sealed class AutorizacionRenovacionConfiguration : IEntityTypeConfiguration<AutorizacionRenovacion>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AutorizacionRenovacion> builder)
    {
        builder.ToTable("AutorizacionRenovacion");
        builder.Property(x => x.CodigoPlan).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Moneda).HasMaxLength(3).IsRequired();
        builder.Property(x => x.VersionCondiciones).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TextoCondicionesUtf8).HasColumnType("varbinary(max)");
        builder.Property(x => x.HuellaCondiciones).HasMaxLength(64);
        builder.Property(x => x.UrlCondiciones).HasMaxLength(2048);
        builder.Property(x => x.ImporteMaximo).HasPrecision(18, 2);
        builder.HasOne(x => x.Cuenta).WithMany().HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TarjetaPago).WithMany().HasForeignKey(x => x.TarjetaPagoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PeriodoContratado).WithMany().HasForeignKey(x => x.PeriodoContratadoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => x.CuentaId).IsUnique().HasFilter("[RevocadaEl] IS NULL");
        builder.ToTable(t => t.HasCheckConstraint("CK_AutorizacionRenovacion_Importe", "[ImporteMaximo] > 0"));
    }
}