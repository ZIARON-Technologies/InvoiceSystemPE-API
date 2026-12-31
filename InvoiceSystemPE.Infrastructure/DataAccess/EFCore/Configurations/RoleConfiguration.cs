using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Security.Role</c> (entidad <see cref="Role"/>).
/// </summary>
public class RoleConfiguration : IEntityTypeConfiguration<Role>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Role", "Security");
        builder.Property(x => x.Name).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(200);
        builder.HasOne(x => x.Account).WithMany(x => x.Roles).HasForeignKey(x => x.AccountId);
        builder.HasIndex(x => new { x.AccountId, x.Name }).IsUnique();
        builder.HasIndex(x => x.PublicId).IsUnique();
    }
}