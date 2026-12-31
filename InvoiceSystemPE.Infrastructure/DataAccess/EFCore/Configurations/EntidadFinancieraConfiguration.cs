using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones del catálogo administrable de entidades financieras.</summary>
public sealed class EntidadFinancieraConfiguration : IEntityTypeConfiguration<EntidadFinanciera>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EntidadFinanciera> builder)
    {
        builder.ToTable("EntidadFinanciera");
        builder.Property(x => x.Codigo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasIndex(x => x.Nombre).IsUnique();
    }
}