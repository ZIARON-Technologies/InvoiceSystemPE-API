using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Persistencia de enlaces públicos temporales para compartir comprobantes.</summary>
public sealed class EnlaceCompartirComprobanteConfiguration : IEntityTypeConfiguration<EnlaceCompartirComprobante>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EnlaceCompartirComprobante> builder)
    {
        builder.ToTable("EnlaceCompartirComprobante");
        builder.Property(x => x.HashToken).Ascii(64).IsRequired();
        builder.HasOne(x => x.Comprobante).WithMany().HasForeignKey(x => x.ComprobanteId);
        builder.HasIndex(x => x.HashToken).IsUnique();
        builder.HasIndex(x => new { x.EmpresaId, x.ComprobanteId, x.ExpiraEl });
    }
}