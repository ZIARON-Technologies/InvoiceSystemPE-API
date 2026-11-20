using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class PlanConfiguration : IEntityTypeConfiguration<Plan>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Plan> builder)
    {
        builder.ToTable("Plan");
        builder.Property(x => x.Codigo).Ascii(20).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(60).IsRequired();
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.Property(x => x.Descripcion).Ascii(180).IsRequired();
        builder.Property(x => x.PrecioMensual).HasPrecision(18, 2);
        builder.Property(x => x.PrecioAnual).HasPrecision(18, 2);
        builder.HasData(
            new Plan { Id = 1, Codigo = "PRUEBA", Nombre = "Período de prueba", Descripcion = "Conoce el panel con hasta tres empresas antes de elegir un plan.", PrecioMensual = 0, PrecioAnual = 0, Orden = 1, MaxEmpresas = 3, MaxUsuarios = 2, MaxComprobantesMes = 100, PermiteApi = false, Activo = true, CreadoEl = new DateTime(2026, 11, 16, 0, 0, 0, DateTimeKind.Utc) },
            new Plan { Id = 2, Codigo = "BASICO", Nombre = "Básico", Descripcion = "Para un negocio que emite desde el panel.", PrecioMensual = 39, PrecioAnual = 390, Orden = 2, MaxEmpresas = 1, MaxUsuarios = 2, MaxComprobantesMes = 1000, PermiteApi = false, Activo = true, CreadoEl = new DateTime(2026, 11, 17, 0, 0, 0, DateTimeKind.Utc) },
            new Plan { Id = 3, Codigo = "PRO", Nombre = "Pro API", Descripcion = "Para integrar la facturación a tu propio sistema.", PrecioMensual = 59, PrecioAnual = 590, Orden = 3, Recomendado = true, MaxEmpresas = 1, MaxUsuarios = 5, MaxComprobantesMes = 1500, PermiteApi = true, Activo = true, CreadoEl = new DateTime(2026, 11, 17, 0, 0, 0, DateTimeKind.Utc) },
            new Plan { Id = 4, Codigo = "MULTI", Nombre = "Multiempresa", Descripcion = "Para estudios contables y equipos con varias empresas.", PrecioMensual = 149, PrecioAnual = 1490, Orden = 4, MaxEmpresas = 5, MaxUsuarios = 15, MaxComprobantesMes = 5000, PermiteApi = true, Activo = true, CreadoEl = new DateTime(2026, 11, 17, 0, 0, 0, DateTimeKind.Utc) });
    }
}