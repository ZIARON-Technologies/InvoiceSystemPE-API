using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> builder)
    {
        builder.ToTable("Plan");
        builder.Property(x => x.Codigo).Ascii(20).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(60).IsRequired();
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasData(new Plan { Id = 1, Codigo = "PRUEBA", Nombre = "Prueba", MaxEmpresas = 1, MaxUsuarios = 2, MaxComprobantesMes = 50, PermiteApi = true, Activo = true, CreadoEl = new DateTime(2026, 11, 16, 0, 0, 0, DateTimeKind.Utc) });
    }
}