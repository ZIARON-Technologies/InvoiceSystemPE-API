using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.DocumentLine</c> (entidad <see cref="DocumentLine"/>).
/// </summary>
public class DocumentLineConfiguration : IEntityTypeConfiguration<DocumentLine>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<DocumentLine> builder)
    {
        builder.ToTable("DocumentLine", "Billing");
        builder.Property(x => x.Code).Ascii(30);
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.UnitOfMeasure).Ascii(3).IsRequired();
        builder.Property(x => x.SunatProductCode).Ascii(8);
        builder.Property(x => x.Quantity).Unit();
        builder.Property(x => x.UnitValue).Unit();
        builder.Property(x => x.UnitPrice).Unit();
        builder.Property(x => x.IgvAffectationType).FixedCode(2);
        builder.Property(x => x.IgvPercentage).HasPrecision(5, 2);
        builder.HasOne(x => x.Document).WithMany(x => x.Items).HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        builder.HasIndex(x => new { x.DocumentId, x.Order }).IsUnique();
    }
}