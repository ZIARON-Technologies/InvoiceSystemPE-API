using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Platform.AccountUser</c> (entidad <see cref="AccountUser"/>).
/// </summary>
public class AccountUserConfiguration : IEntityTypeConfiguration<AccountUser>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<AccountUser> builder)
    {
        builder.ToTable("AccountUser", "Platform");
        builder.HasOne(x => x.Account).WithMany(x => x.Users).HasForeignKey(x => x.AccountId);
        builder.HasOne(x => x.User).WithMany(x => x.Accounts).HasForeignKey(x => x.UserId);
        builder.HasIndex(x => new { x.AccountId, x.UserId }).IsUnique();
    }
}