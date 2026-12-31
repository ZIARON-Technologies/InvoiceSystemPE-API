using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Anticipos descontados en una factura final.
/// </summary>
public class DocumentPrepaymentConfiguration : IEntityTypeConfiguration<DocumentPrepayment>
{
    /// <summary>
    /// Configura la tabla DocumentPrepayment.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<DocumentPrepayment> builder)
    {
        builder.ToTable("DocumentPrepayment", "Billing");
        builder.Property(x => x.DocumentType).FixedCode(2);
        builder.Property(x => x.SeriesNumber).Ascii(13).IsRequired();
        builder.Property(x => x.Total).HasPrecision(18, 2);
        builder.Property(x => x.Taxable).HasPrecision(18, 2);
        builder.Property(x => x.Exempt).HasPrecision(18, 2);
        builder.Property(x => x.Nontaxable).HasPrecision(18, 2);
        builder.HasOne(x => x.Document).WithMany(x => x.Prepayments).HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Prepayment).WithMany().HasForeignKey(x => x.PrepaymentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.DocumentId, x.Order }).IsUnique();
        builder.HasIndex(x => x.PrepaymentId);
    }
}