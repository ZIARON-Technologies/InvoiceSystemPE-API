using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Tabla Auditoria. Índices según las consultas reales: actividad reciente del usuario, avisos por empresa y acción, y la
/// consulta administrativa por cuenta o empresa ordenada por fecha. Las consultas sin filtro de cuenta, empresa ni usuario
/// se ordenan por la clave (Id creciente en el tiempo) y no necesitan otro índice. No se indexa Correlacion: la búsqueda
/// por seguimiento es esporádica y siempre va acotada por fechas.
/// </summary>
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLog", "Audit");
        builder.Property(x => x.Action).Ascii(80).IsRequired();
        builder.Property(x => x.Entity).Ascii(80);
        builder.Property(x => x.EntityId).Ascii(50);
        builder.Property(x => x.Ip).Ascii(45);
        builder.Property(x => x.Result).Ascii(20).IsRequired().HasDefaultValue("success");
        builder.Property(x => x.Correlation).Ascii(64);
        builder.HasIndex(x => new { x.AccountId, x.Date });
        builder.HasIndex(x => new { x.CompanyId, x.Date });
        builder.HasIndex(x => new { x.UserId, x.Date, x.Id });
        builder.HasIndex(x => new { x.CompanyId, x.Action, x.Date });
    }
}