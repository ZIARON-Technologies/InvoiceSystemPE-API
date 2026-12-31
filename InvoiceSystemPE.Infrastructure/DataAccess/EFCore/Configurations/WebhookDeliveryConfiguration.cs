using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Integration.WebhookDelivery</c> (entidad <see cref="WebhookDelivery"/>).
/// </summary>
public sealed class WebhookDeliveryConfiguration : IEntityTypeConfiguration<WebhookDelivery>
{
    /// <summary>
    /// Configura la tabla, sus columnas, relaciones e índices.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<WebhookDelivery> builder)
    {
        builder.ToTable("WebhookDelivery", "Integration");
        builder.Property(x => x.Event).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EventId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Load).HasMaxLength(16000).IsRequired();
        builder.Property(x => x.Response).HasMaxLength(2000);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => new { x.WebhookId, x.EventId }).IsUnique();
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });
    }
}