using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.SunatSubmission</c> (entidad <see cref="SunatSubmission"/>).
/// </summary>
public class SunatSubmissionConfiguration : IEntityTypeConfiguration<SunatSubmission>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<SunatSubmission> builder)
    {
        builder.ToTable("SunatSubmission", "Billing");
        builder.Property(x => x.Code).Ascii(10);
        builder.Property(x => x.Message).HasMaxLength(1000);
        builder.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId);
        builder.HasOne(x => x.DailySummary).WithMany().HasForeignKey(x => x.DailySummaryId);
        builder.HasOne(x => x.VoidingCommunication).WithMany().HasForeignKey(x => x.VoidingCommunicationId);
        builder.HasIndex(x => x.DocumentId);
        builder.HasIndex(x => new { x.CompanyId, x.Date });
    }
}