using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.Company</c> (entidad <see cref="Company"/>).
/// </summary>
public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Company", "Billing");
        builder.Property(x => x.Ruc).FixedCode(11);
        builder.Property(x => x.LegalName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.TradeName).HasMaxLength(200);
        builder.Property(x => x.Address).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Neighborhood).HasMaxLength(100);
        builder.Property(x => x.Department).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Province).HasMaxLength(50).IsRequired();
        builder.Property(x => x.District).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Ubigeo).FixedCode(6);
        builder.Property(x => x.EstablishmentCode).FixedCode(4);
        builder.Property(x => x.DetractionAccount).Ascii(30);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property(x => x.Phone).Ascii(20);
        builder.Property(x => x.WebSite).HasMaxLength(200);
        builder.Property(x => x.LogoPath).HasMaxLength(300);
        builder.HasOne(x => x.Account).WithMany(x => x.Companies).HasForeignKey(x => x.AccountId);
        builder.HasIndex(x => new { x.AccountId, x.Ruc }).IsUnique();
        builder.HasIndex(x => x.PublicId).IsUnique();
    }
}