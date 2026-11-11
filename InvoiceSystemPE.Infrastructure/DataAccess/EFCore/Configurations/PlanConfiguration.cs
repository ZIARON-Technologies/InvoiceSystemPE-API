using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class PlanConfiguration : IEntityTypeConfiguration<PlanEntity>
{
    public void Configure(EntityTypeBuilder<PlanEntity> builder)
    {
        builder.ToTable("Plan");
        builder.Property(x => x.Codigo).Ascii(20).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(60).IsRequired();
        builder.HasIndex(x => x.Codigo).IsUnique();
    }
}
