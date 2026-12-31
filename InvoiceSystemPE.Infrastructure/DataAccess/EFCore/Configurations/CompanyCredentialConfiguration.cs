using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.CompanyCredential</c> (entidad <see cref="CompanyCredential"/>).
/// </summary>
public class CompanyCredentialConfiguration : IEntityTypeConfiguration<CompanyCredential>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<CompanyCredential> builder)
    {
        builder.ToTable("CompanyCredential", "Billing");
        builder.Property(x => x.SolUser).Ascii(20);
        builder.Property(x => x.SolPasswordSecret).Ascii(150);
        builder.Property(x => x.CertificateSecret).Ascii(150);
        builder.Property(x => x.HolderCertificate).HasMaxLength(200);
        builder.Property(x => x.OseUrl).HasMaxLength(300);
        builder.HasOne(x => x.Company).WithOne(x => x.Credential).HasForeignKey<CompanyCredential>(x => x.CompanyId);
        builder.HasIndex(x => x.CompanyId).IsUnique();
    }
}