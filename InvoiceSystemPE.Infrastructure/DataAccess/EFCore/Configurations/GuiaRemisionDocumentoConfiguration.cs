using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Documentos relacionados a una guía de remisión.
/// </summary>
public class GuiaRemisionDocumentoConfiguration : IEntityTypeConfiguration<GuiaRemisionDocumento>
{
    /// <summary>
    /// Configura la tabla GuiaRemisionDocumento.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<GuiaRemisionDocumento> builder)
    {
        builder.ToTable("GuiaRemisionDocumento");
        builder.Property(x => x.TipoDocumento).CodigoFijo(2);
        builder.Property(x => x.Numero).Ascii(100).IsRequired();
        builder.Property(x => x.RucEmisor).CodigoFijoOpcional(11);
        builder.HasOne(x => x.GuiaRemision).WithMany(x => x.Documentos).HasForeignKey(x => x.GuiaRemisionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.EmpresaId, x.GuiaRemisionId, x.Orden }).IsUnique();
    }
}