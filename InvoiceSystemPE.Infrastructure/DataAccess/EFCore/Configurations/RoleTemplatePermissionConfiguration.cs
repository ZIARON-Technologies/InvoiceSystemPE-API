using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Security.RoleTemplatePermission</c>.
/// </summary>
public class RoleTemplatePermissionConfiguration : IEntityTypeConfiguration<RoleTemplatePermission>
{
    /// <summary>
    /// Configura la tabla: cada permiso una sola vez por perfil predefinido.
    /// </summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<RoleTemplatePermission> builder)
    {
        builder.ToTable("RoleTemplatePermission", "Security");
        builder.HasOne(x => x.RoleTemplate).WithMany(x => x.Permissions).HasForeignKey(x => x.RoleTemplateId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Permission).WithMany().HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.RoleTemplateId, x.PermissionId }).IsUnique();
    }
}