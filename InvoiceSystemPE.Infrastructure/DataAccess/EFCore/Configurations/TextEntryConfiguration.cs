using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Localization.TextEntry</c> (entidad <see cref="TextEntry"/>).
/// </summary>
public class TextEntryConfiguration : IEntityTypeConfiguration<TextEntry>
{
    /// <summary>
    /// Configura la tabla <c>Localization.TextEntry</c>: una clave única por texto y su área.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<TextEntry> builder)
    {
        builder.ToTable("TextEntry", "Localization");
        builder.Property(x => x.Key).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Area).HasMaxLength(10).IsRequired();
        builder.HasIndex(x => x.Key).IsUnique();
        builder.HasIndex(x => x.Area);
    }
}