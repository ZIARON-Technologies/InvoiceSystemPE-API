using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.Customer</c> (entidad <see cref="Customer"/>).
/// </summary>
public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customer", "Billing");
        builder.Property(x => x.IdentityDocumentType).Ascii(1).IsFixedLength().IsRequired();
        builder.Property(x => x.DocumentNumber).Ascii(15).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(250);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property(x => x.Phone).Ascii(20);
        builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
        builder.HasIndex(x => new { x.CompanyId, x.IdentityDocumentType, x.DocumentNumber }).IsUnique();
        builder.HasIndex(x => x.PublicId).IsUnique();
    }
}