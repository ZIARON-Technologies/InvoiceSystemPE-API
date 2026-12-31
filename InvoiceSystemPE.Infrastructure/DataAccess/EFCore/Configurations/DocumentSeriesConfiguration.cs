using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.DocumentSeries</c> (entidad <see cref="DocumentSeries"/>).
/// </summary>
public class DocumentSeriesConfiguration : IEntityTypeConfiguration<DocumentSeries>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<DocumentSeries> builder)
    {
        builder.ToTable("DocumentSeries", "Billing");
        builder.Property(x => x.DocumentType).FixedCode(2);
        builder.Property(x => x.Code).FixedCode(4);
        builder.Property(x => x.RowVersion).IsRowVersion().IsRequired();
        builder.HasOne(x => x.Company).WithMany(x => x.Series).HasForeignKey(x => x.CompanyId);
        builder.HasIndex(x => new { x.CompanyId, x.DocumentType, x.Code }).IsUnique();
    }
}