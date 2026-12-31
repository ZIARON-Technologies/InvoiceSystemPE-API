using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Security.RolePermission</c> (entidad <see cref="RolePermission"/>).
/// </summary>
public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermission", "Security");
        builder.Property(x => x.Permission).Ascii(50).IsRequired();
        // Los permisos son parte del perfil: se borran con él.
        builder.HasOne(x => x.Role).WithMany(x => x.Permissions).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.RoleId, x.Permission }).IsUnique();
    }
}