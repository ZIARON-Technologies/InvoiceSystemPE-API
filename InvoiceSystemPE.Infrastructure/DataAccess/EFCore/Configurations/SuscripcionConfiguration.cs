using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class SuscripcionConfiguration : IEntityTypeConfiguration<Suscripcion>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Suscripcion> builder)
    {
        builder.ToTable("Suscripcion");
        builder.HasOne(x => x.Cuenta).WithMany(x => x.Suscripciones).HasForeignKey(x => x.CuentaId);
        builder.HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.PlanId);
        builder.HasIndex(x => new { x.CuentaId, x.Estado });
    }
}