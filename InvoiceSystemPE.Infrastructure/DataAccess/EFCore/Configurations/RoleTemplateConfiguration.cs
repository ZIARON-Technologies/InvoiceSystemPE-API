using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Security.RoleTemplate</c>.
/// </summary>
public class RoleTemplateConfiguration : IEntityTypeConfiguration<RoleTemplate>
{
    /// <summary>
    /// Configura la tabla: un código único por perfil predefinido.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<RoleTemplate> builder)
    {
        builder.ToTable("RoleTemplate", "Security");
        builder.Property(x => x.Code).Ascii(30).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
    }
}