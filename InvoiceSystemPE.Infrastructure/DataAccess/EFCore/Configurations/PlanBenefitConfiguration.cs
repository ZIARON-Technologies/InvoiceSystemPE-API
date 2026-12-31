using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Configuración y textos semilla de los beneficios comerciales.</summary>
public sealed class PlanBenefitConfiguration : IEntityTypeConfiguration<PlanBenefit>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<PlanBenefit> builder)
    {
        builder.ToTable("PlanBenefit", "Platform");
        builder.Property(x => x.Text).Ascii(160).IsRequired();
        builder.HasOne(x => x.Plan).WithMany(x => x.Benefits).HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
    }
}