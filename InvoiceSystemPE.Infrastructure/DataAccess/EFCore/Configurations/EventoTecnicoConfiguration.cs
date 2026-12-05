using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Tabla EventoTecnico: solo inserciones en lote desde segundo plano. Un único índice por tipo y clave para la consulta
/// administrativa filtrada por tipo; el resto se recorre por la clave (Id creciente en el tiempo) acotado por fechas.
/// </summary>
public class EventoTecnicoConfiguration : IEntityTypeConfiguration<EventoTecnico>
{
    /// <summary>
    /// Configura la tabla, los largos y el índice.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<EventoTecnico> builder)
    {
        builder.ToTable("EventoTecnico");
        builder.Property(x => x.Origen).Ascii(20).IsRequired();
        builder.Property(x => x.Tipo).Ascii(40).IsRequired();
        builder.Property(x => x.Ruta).Ascii(200);
        builder.Property(x => x.Metodo).Ascii(10);
        builder.Property(x => x.Mensaje).Ascii(500);
        builder.Property(x => x.Detalle).Ascii(4000);
        builder.Property(x => x.Correlacion).Ascii(64);
        builder.HasIndex(x => new { x.Tipo, x.Id });
    }
}