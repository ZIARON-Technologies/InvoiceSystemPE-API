using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Security.PermissionGroup</c>.
/// </summary>
public class PermissionGroupConfiguration : IEntityTypeConfiguration<PermissionGroup>
{
    /// <summary>
    /// Configura la tabla: un código único por grupo.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<PermissionGroup> builder)
    {
        builder.ToTable("PermissionGroup", "Security");
        builder.Property(x => x.Code).Ascii(30).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
    }
}