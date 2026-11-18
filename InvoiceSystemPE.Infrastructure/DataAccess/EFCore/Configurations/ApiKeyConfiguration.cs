using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ApiKeyConfiguration : IEntityTypeConfiguration<ApiKey>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<ApiKey> builder)
    {
        builder.ToTable("ApiKey");
        builder.Property(x => x.Nombre).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Prefijo).Ascii(20).IsRequired();
        builder.Property(x => x.HashClave).Ascii(100).IsRequired();
        builder.HasOne(x => x.Cuenta).WithMany(x => x.ApiKeys).HasForeignKey(x => x.CuentaId);
        builder.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId);
        builder.HasIndex(x => x.HashClave).IsUnique();
        builder.HasIndex(x => x.IdPublico).IsUnique();
    }
}