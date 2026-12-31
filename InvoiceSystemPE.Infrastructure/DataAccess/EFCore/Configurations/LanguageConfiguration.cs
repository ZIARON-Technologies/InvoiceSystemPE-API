using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Localization.Language</c> (entidad <see cref="Language"/>).
/// </summary>
public class LanguageConfiguration : IEntityTypeConfiguration<Language>
{
    /// <summary>
    /// Configura la tabla <c>Localization.Language</c>: un código BCP 47 único por idioma.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<Language> builder)
    {
        builder.ToTable("Language", "Localization");
        builder.Property(x => x.Code).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(60).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
    }
}