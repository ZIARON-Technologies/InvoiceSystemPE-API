using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.DailySummaryLine</c> (entidad <see cref="DailySummaryLine"/>).
/// </summary>
public class DailySummaryLineConfiguration : IEntityTypeConfiguration<DailySummaryLine>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<DailySummaryLine> builder)
    {
        builder.ToTable("DailySummaryLine", "Billing");
        builder.HasOne(x => x.DailySummary).WithMany(x => x.Details).HasForeignKey(x => x.DailySummaryId);
        builder.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId);
        builder.HasIndex(x => new { x.DailySummaryId, x.DocumentId }).IsUnique();
    }
}