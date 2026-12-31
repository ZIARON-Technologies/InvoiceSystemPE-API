using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Security.CompanyUser</c> (entidad <see cref="CompanyUser"/>).
/// </summary>
public class CompanyUserConfiguration : IEntityTypeConfiguration<CompanyUser>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<CompanyUser> builder)
    {
        builder.ToTable("CompanyUser", "Security");
        builder.HasOne(x => x.Company).WithMany(x => x.Users).HasForeignKey(x => x.CompanyId);
        builder.HasOne(x => x.User).WithMany(x => x.Companies).HasForeignKey(x => x.UserId);
        builder.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId);
        builder.HasIndex(x => new { x.CompanyId, x.UserId }).IsUnique();
        builder.HasIndex(x => x.UserId);
    }
}