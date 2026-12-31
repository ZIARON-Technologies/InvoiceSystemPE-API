using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Persistencia de los bienes trasladados por una GRE.
/// </summary>
public class DespatchAdviceLineConfiguration : IEntityTypeConfiguration<DespatchAdviceLine>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<DespatchAdviceLine> builder)
    {
        builder.ToTable("DespatchAdviceLine", "Billing");
        builder.Property(x => x.Code).Ascii(100);
        builder.Property(x => x.Description).Ascii(500).IsRequired();
        builder.Property(x => x.UnitOfMeasure).FixedCode(3);
        builder.Property(x => x.Quantity).HasPrecision(18, 10);
        builder.HasOne(x => x.DespatchAdvice).WithMany(x => x.Items).HasForeignKey(x => x.DespatchAdviceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.CompanyId, x.DespatchAdviceId, x.Order }).IsUnique();
    }
}