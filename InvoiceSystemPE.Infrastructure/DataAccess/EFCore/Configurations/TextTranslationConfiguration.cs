using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Localization.TextTranslation</c> (entidad <see cref="TextTranslation"/>).
/// </summary>
public class TextTranslationConfiguration : IEntityTypeConfiguration<TextTranslation>
{
    /// <summary>
    /// Configura la tabla <c>Localization.TextTranslation</c>: una sola traducción por texto e idioma.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<TextTranslation> builder)
    {
        builder.ToTable("TextTranslation", "Localization");
        builder.Property(x => x.Value).HasMaxLength(4000).IsRequired();
        builder.HasIndex(x => new { x.TextEntryId, x.LanguageId }).IsUnique();
        builder.HasOne(x => x.TextEntry).WithMany(x => x.Translations).HasForeignKey(x => x.TextEntryId);
        builder.HasOne(x => x.Language).WithMany(x => x.Translations).HasForeignKey(x => x.LanguageId);
    }
}