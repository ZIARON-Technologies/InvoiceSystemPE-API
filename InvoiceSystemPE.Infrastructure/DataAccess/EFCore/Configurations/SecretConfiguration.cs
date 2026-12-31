using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Tabla <c>Secreto</c>: valores cifrados con Data Protection, nunca legibles en la base.</summary>
public class SecretConfiguration : IEntityTypeConfiguration<Secret>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Secret> builder)
    {
        builder.ToTable("Secret", "Security");
        builder.Property(x => x.Name).Ascii(150).IsRequired();
        builder.Property(x => x.EncryptedValue).HasColumnType("varbinary(max)").IsRequired();
        builder.HasIndex(x => x.Name).IsUnique();
    }
}