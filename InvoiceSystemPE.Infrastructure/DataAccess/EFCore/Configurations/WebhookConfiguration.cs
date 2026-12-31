using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public sealed class WebhookConfiguration : IEntityTypeConfiguration<Webhook>
{
    public void Configure(EntityTypeBuilder<Webhook> builder)
    {
        builder.ToTable("Webhook");
        builder.Property(x => x.Url).HasMaxLength(2048).IsRequired();
        builder.Property(x => x.SecretoProtegido).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Eventos).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => new { x.EmpresaId, x.Activo });
        builder.HasMany(x => x.Entregas).WithOne(x => x.Webhook).HasForeignKey(x => x.WebhookId).OnDelete(DeleteBehavior.Cascade);
    }
}