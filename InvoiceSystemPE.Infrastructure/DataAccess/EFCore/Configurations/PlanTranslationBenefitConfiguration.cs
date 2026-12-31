using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Platform.PlanTranslationBenefit</c>.
/// </summary>
public class PlanTranslationBenefitConfiguration : IEntityTypeConfiguration<PlanTranslationBenefit>
{
    /// <summary>
    /// Configura la tabla: un orden único por traducción; se borra con la traducción.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<PlanTranslationBenefit> builder)
    {
        builder.ToTable("PlanTranslationBenefit", "Platform");
        builder.Property(x => x.Text).HasMaxLength(160).IsRequired();
        builder.HasOne(x => x.Translation).WithMany(x => x.Benefits).HasForeignKey(x => x.TranslationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.TranslationId, x.Order }).IsUnique();
    }
}