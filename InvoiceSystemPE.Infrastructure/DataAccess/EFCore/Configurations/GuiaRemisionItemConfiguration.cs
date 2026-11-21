using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Persistencia de los bienes trasladados por una GRE.
/// </summary>
public class GuiaRemisionItemConfiguration : IEntityTypeConfiguration<GuiaRemisionItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<GuiaRemisionItem> builder)
    {
        builder.ToTable("GuiaRemisionItem");
        builder.Property(x => x.Codigo).Ascii(100);
        builder.Property(x => x.Descripcion).Ascii(500).IsRequired();
        builder.Property(x => x.UnidadMedida).CodigoFijo(3);
        builder.Property(x => x.Cantidad).HasPrecision(18, 10);
        builder.HasOne(x => x.GuiaRemision).WithMany(x => x.Items).HasForeignKey(x => x.GuiaRemisionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.EmpresaId, x.GuiaRemisionId, x.Orden }).IsUnique();
    }
}