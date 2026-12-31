using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Platform.PlanTranslation</c>.
/// </summary>
public class PlanTranslationConfiguration : IEntityTypeConfiguration<PlanTranslation>
{
    /// <summary>
    /// Configura la tabla: una traducción por plan e idioma; se borra con el plan.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<PlanTranslation> builder)
    {
        builder.ToTable("PlanTranslation", "Platform");
        builder.Property(x => x.Name).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(180).IsRequired();
        builder.HasOne(x => x.Plan).WithMany(x => x.Translations).HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Language).WithMany().HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.PlanId, x.LanguageId }).IsUnique();
    }
}