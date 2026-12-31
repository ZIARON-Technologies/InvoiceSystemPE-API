using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Tabla TechnicalEvent: solo inserciones en lote desde segundo plano. Un único índice por tipo y clave para la consulta
/// administrativa filtrada por tipo; el resto se recorre por la clave (Id creciente en el tiempo) acotado por fechas.
/// </summary>
public class TechnicalEventConfiguration : IEntityTypeConfiguration<TechnicalEvent>
{
    /// <summary>
    /// Configura la tabla, los largos y el índice.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<TechnicalEvent> builder)
    {
        builder.ToTable("TechnicalEvent", "Audit");
        builder.Property(x => x.Source).Ascii(20).IsRequired();
        builder.Property(x => x.Type).Ascii(40).IsRequired();
        builder.Property(x => x.Path).Ascii(200);
        builder.Property(x => x.Method).Ascii(10);
        builder.Property(x => x.Message).Ascii(500);
        builder.Property(x => x.Detail).Ascii(4000);
        builder.Property(x => x.Correlation).Ascii(64);
        builder.HasIndex(x => new { x.Type, x.Id });
    }
}