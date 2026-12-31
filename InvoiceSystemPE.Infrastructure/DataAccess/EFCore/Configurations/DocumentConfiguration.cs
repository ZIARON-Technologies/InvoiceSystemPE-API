using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.Document</c> (entidad <see cref="Document"/>).
/// </summary>
public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Document", "Billing");
        builder.Property(x => x.DocumentType).FixedCode(2);
        builder.Property(x => x.Series).FixedCode(4);
        builder.Property(x => x.Currency).FixedCode(3);
        builder.Property(x => x.ExchangeRate).HasPrecision(9, 3);
        builder.Property(x => x.OperationType).FixedCode(4);

        builder.Property(x => x.CustomerDocumentType).Ascii(1).IsFixedLength().IsRequired();
        builder.Property(x => x.CustomerDocumentNumber).Ascii(15).IsRequired();
        builder.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CustomerAddress).HasMaxLength(250);
        builder.Property(x => x.CustomerEmail).HasMaxLength(254);

        builder.Property(x => x.IgvPercentage).HasPrecision(5, 2);
        builder.Property(x => x.AmountInWords).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Observations).HasMaxLength(500);
        builder.Property(x => x.SalePriceTotal).HasPrecision(18, 2);
        builder.Property(x => x.PrepaymentsTotal).HasPrecision(18, 2);
        builder.Property(x => x.TaxablePrepayments).HasPrecision(18, 2);
        builder.Property(x => x.ExemptPrepayments).HasPrecision(18, 2);
        builder.Property(x => x.NontaxablePrepayments).HasPrecision(18, 2);
        builder.Property(x => x.DetractionCode).OptionalFixedCode(3);
        builder.Property(x => x.DetractionPercentage).HasPrecision(6, 3);
        builder.Property(x => x.DetractionAmount).HasPrecision(18, 2);
        builder.Property(x => x.AccountDetraction).Ascii(30);
        builder.Property(x => x.DetractionPaymentMethod).OptionalFixedCode(3);
        builder.Property(x => x.PerceptionCode).OptionalFixedCode(2);
        builder.Property(x => x.PerceptionPercentage).HasPrecision(6, 3);
        builder.Property(x => x.PerceptionBase).HasPrecision(18, 2);
        builder.Property(x => x.PerceptionAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalPerception).HasPrecision(18, 2);
        builder.Property(x => x.WithholdingPercentage).HasPrecision(6, 3);
        builder.Property(x => x.WithholdingBase).HasPrecision(18, 2);
        builder.Property(x => x.WithholdingAmount).HasPrecision(18, 2);

        builder.Property(x => x.ModifiedDocumentType).OptionalFixedCode(2);
        builder.Property(x => x.ModifiedDocumentSeries).OptionalFixedCode(4);
        builder.Property(x => x.ReasonCode).OptionalFixedCode(2);
        builder.Property(x => x.DescriptionReason).HasMaxLength(500);

        builder.Property(x => x.HashCode).Ascii(100);
        builder.Property(x => x.XmlPath).HasMaxLength(300);
        builder.Property(x => x.CdrPath).HasMaxLength(300);
        builder.Property(x => x.PdfPath).HasMaxLength(300);
        builder.Property(x => x.SunatCode).Ascii(10);
        builder.Property(x => x.SunatMessage).HasMaxLength(1000);
        builder.Property(x => x.IdempotencyKey).Ascii(80);
        builder.Property(x => x.IdempotencyFingerprint).Ascii(64);
        builder.Property(x => x.RowVersion).IsRowVersion().IsRequired();

        builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
        builder.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
        builder.HasOne(x => x.ModifiedDocument).WithMany().HasForeignKey(x => x.ModifiedDocumentId);
        builder.HasOne(x => x.ApiKey).WithMany().HasForeignKey(x => x.ApiKeyId);

        builder.HasIndex(x => new { x.CompanyId, x.DocumentType, x.Series, x.Number }).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.IssueDate });
        builder.HasIndex(x => new { x.CompanyId, x.Status });
        // Para el Worker: comprobantes por enviar o reintentar.
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });
        builder.HasIndex(x => new { x.CompanyId, x.IdempotencyKey }).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
        builder.HasIndex(x => x.PublicId).IsUnique();
    }
}