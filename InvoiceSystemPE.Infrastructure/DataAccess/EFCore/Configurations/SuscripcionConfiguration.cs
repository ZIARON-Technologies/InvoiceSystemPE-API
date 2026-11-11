using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class SuscripcionConfiguration : IEntityTypeConfiguration<SuscripcionEntity>
{
    public void Configure(EntityTypeBuilder<SuscripcionEntity> builder)
    {
        builder.ToTable("Suscripcion");
        builder.HasOne(x => x.Cuenta).WithMany(x => x.Suscripciones).HasForeignKey(x => x.CuentaId);
        builder.HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.PlanId);
        builder.HasIndex(x => new { x.CuentaId, x.Estado });
    }
}
