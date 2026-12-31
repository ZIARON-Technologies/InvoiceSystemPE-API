using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Integration.Webhook</c> (entidad <see cref="Webhook"/>).
/// </summary>
public sealed class WebhookConfiguration : IEntityTypeConfiguration<Webhook>
{
    /// <summary>
    /// Configura la tabla, sus columnas, relaciones e índices.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<Webhook> builder)
    {
        builder.ToTable("Webhook", "Integration");
        builder.Property(x => x.Url).HasMaxLength(2048).IsRequired();
        builder.Property(x => x.ProtectedSecret).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Events).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.Active });
        builder.HasMany(x => x.Deliveries).WithOne(x => x.Webhook).HasForeignKey(x => x.WebhookId).OnDelete(DeleteBehavior.Cascade);
    }
}