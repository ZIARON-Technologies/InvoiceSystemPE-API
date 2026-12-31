using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de las asignaciones operativas de plataforma.</summary>
public sealed class PlatformUserPermissionConfiguration : IEntityTypeConfiguration<PlatformUserPermission>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<PlatformUserPermission> builder)
    {
        builder.ToTable("PlatformUserPermission", "Security");
        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.UserId, x.Code }).IsUnique();
    }
}