using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.Product</c> (entidad <see cref="Product"/>).
/// </summary>
public class ProductConfiguration : IEntityTypeConfiguration<Product>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Product", "Billing");
        builder.Property(x => x.Code).Ascii(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.UnitOfMeasure).Ascii(3).IsRequired();
        builder.Property(x => x.UnitPrice).Unit();
        builder.Property(x => x.Currency).FixedCode(3);
        builder.Property(x => x.IgvAffectationType).FixedCode(2);
        builder.Property(x => x.SunatProductCode).Ascii(8);
        builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
        builder.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.HasIndex(x => x.PublicId).IsUnique();
    }
}