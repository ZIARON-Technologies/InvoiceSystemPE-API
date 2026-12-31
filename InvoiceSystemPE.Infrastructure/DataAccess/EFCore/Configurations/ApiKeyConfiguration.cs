using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Security.ApiKey</c> (entidad <see cref="ApiKey"/>).
/// </summary>
public class ApiKeyConfiguration : IEntityTypeConfiguration<ApiKey>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<ApiKey> builder)
    {
        builder.ToTable("ApiKey", "Security");
        builder.Property(x => x.Name).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Prefix).Ascii(20).IsRequired();
        builder.Property(x => x.KeyHash).Ascii(100).IsRequired();
        builder.HasOne(x => x.Account).WithMany(x => x.ApiKeys).HasForeignKey(x => x.AccountId);
        builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
        builder.HasIndex(x => x.KeyHash).IsUnique();
        builder.HasIndex(x => x.PublicId).IsUnique();
    }
}