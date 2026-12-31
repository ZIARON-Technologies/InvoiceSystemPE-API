using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones del registro de tarjetas tokenizadas.</summary>
public sealed class TarjetaPagoConfiguration : IEntityTypeConfiguration<TarjetaPago>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TarjetaPago> builder)
    {
        builder.ToTable("TarjetaPago");
        builder.Property(x => x.VersionCondiciones).HasMaxLength(40).IsRequired();
        builder.Property(x => x.TextoCondicionesUtf8).HasColumnType("varbinary(max)");
        builder.Property(x => x.HuellaCondiciones).HasMaxLength(64);
        builder.Property(x => x.UrlCondiciones).HasMaxLength(2048);
        builder.Property(x => x.ClienteProtegido).HasMaxLength(1024);
        builder.Property(x => x.TarjetaProtegida).HasMaxLength(1024);
        builder.Property(x => x.Marca).HasMaxLength(40);
        builder.Property(x => x.UltimosCuatro).HasMaxLength(4);
        builder.HasOne(x => x.Cuenta).WithMany().HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => new { x.CuentaId, x.ClaveIdempotencia }).IsUnique();
        builder.HasIndex(x => new { x.CuentaId, x.Estado });
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_TarjetaPago_Estado", "[Estado] IN (1, 2, 3, 4)");
            t.HasCheckConstraint("CK_TarjetaPago_Activa", "[Estado] <> 2 OR ([ClienteProtegido] IS NOT NULL AND [TarjetaProtegida] IS NOT NULL AND [Marca] IS NOT NULL AND [UltimosCuatro] IS NOT NULL AND LEN([UltimosCuatro]) = 4 AND [UltimosCuatro] NOT LIKE '%[^0-9]%')");
        });
    }
}