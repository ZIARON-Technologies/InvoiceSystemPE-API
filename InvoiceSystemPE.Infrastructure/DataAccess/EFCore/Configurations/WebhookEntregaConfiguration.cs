using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public sealed class WebhookEntregaConfiguration : IEntityTypeConfiguration<WebhookEntrega>
{
    public void Configure(EntityTypeBuilder<WebhookEntrega> builder)
    {
        builder.ToTable("WebhookEntrega");
        builder.Property(x => x.Evento).HasMaxLength(100).IsRequired();
        builder.Property(x => x.IdEvento).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Carga).HasMaxLength(16000).IsRequired();
        builder.Property(x => x.Respuesta).HasMaxLength(2000);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => new { x.WebhookId, x.IdEvento }).IsUnique();
        builder.HasIndex(x => new { x.Estado, x.ProximoIntento });
    }
}