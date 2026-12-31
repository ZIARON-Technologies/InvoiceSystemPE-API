using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Tabla <c>Secreto</c>: valores cifrados con Data Protection, nunca legibles en la base.</summary>
public class SecretoConfiguration : IEntityTypeConfiguration<Secreto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Secreto> builder)
    {
        builder.ToTable("Secreto");
        builder.Property(x => x.Nombre).Ascii(150).IsRequired();
        builder.Property(x => x.ValorCifrado).HasColumnType("varbinary(max)").IsRequired();
        builder.HasIndex(x => x.Nombre).IsUnique();
    }
}