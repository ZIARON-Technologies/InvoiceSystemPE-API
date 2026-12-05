using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Índices y restricciones de reservas promocionales.</summary>
public sealed class RedencionCuponConfiguration : IEntityTypeConfiguration<RedencionCupon>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RedencionCupon> builder)
    {
        builder.ToTable("RedencionCupon");
        builder.Property(x => x.Porcentaje).HasPrecision(5, 2);
        builder.Property(x => x.Descuento).HasPrecision(18, 2);
        builder.HasIndex(x => x.OrdenId).IsUnique();
        builder.HasIndex(x => new { x.CuponId, x.Estado, x.ReservaVenceEl });
        builder.HasOne(x => x.Cupon).WithMany().HasForeignKey(x => x.CuponId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Cuenta).WithMany().HasForeignKey(x => x.CuentaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Orden).WithMany().HasForeignKey(x => x.OrdenId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_RedencionCupon_Reglas", "[Estado] IN (1,2,3) AND [Porcentaje] > 0 AND [Porcentaje] <= 100 AND [Descuento] >= 0"));
    }
}