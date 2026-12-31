using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Persistencia de enlaces públicos temporales para compartir comprobantes.</summary>
public sealed class DocumentShareLinkConfiguration : IEntityTypeConfiguration<DocumentShareLink>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<DocumentShareLink> builder)
    {
        builder.ToTable("DocumentShareLink", "Integration");
        builder.Property(x => x.HashToken).Ascii(64).IsRequired();
        builder.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId);
        builder.HasIndex(x => x.HashToken).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.DocumentId, x.ExpiresAt });
    }
}