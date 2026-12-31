using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Documentos relacionados a una guía de remisión.
/// </summary>
public class DespatchAdviceRelatedDocumentConfiguration : IEntityTypeConfiguration<DespatchAdviceRelatedDocument>
{
    /// <summary>
    /// Configura la tabla DespatchAdviceRelatedDocument.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<DespatchAdviceRelatedDocument> builder)
    {
        builder.ToTable("DespatchAdviceRelatedDocument", "Billing");
        builder.Property(x => x.DocumentType).FixedCode(2);
        builder.Property(x => x.Number).Ascii(100).IsRequired();
        builder.Property(x => x.IssuerRuc).OptionalFixedCode(11);
        builder.HasOne(x => x.DespatchAdvice).WithMany(x => x.Documents).HasForeignKey(x => x.DespatchAdviceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.CompanyId, x.DespatchAdviceId, x.Order }).IsUnique();
    }
}