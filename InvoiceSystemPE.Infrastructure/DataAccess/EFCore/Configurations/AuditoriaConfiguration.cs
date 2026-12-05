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
public class AuditoriaConfiguration : IEntityTypeConfiguration<Auditoria>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Auditoria> builder)
    {
        builder.ToTable("Auditoria");
        builder.Property(x => x.Accion).Ascii(80).IsRequired();
        builder.Property(x => x.Entidad).Ascii(80);
        builder.Property(x => x.EntidadId).Ascii(50);
        builder.Property(x => x.Ip).Ascii(45);
        builder.Property(x => x.Resultado).Ascii(20).IsRequired().HasDefaultValue("exito");
        builder.Property(x => x.Correlacion).Ascii(64);
        builder.HasIndex(x => new { x.CuentaId, x.Fecha });
        builder.HasIndex(x => new { x.EmpresaId, x.Fecha });
        builder.HasIndex(x => new { x.UsuarioId, x.Fecha, x.Id });
        builder.HasIndex(x => new { x.EmpresaId, x.Accion, x.Fecha });
    }
}