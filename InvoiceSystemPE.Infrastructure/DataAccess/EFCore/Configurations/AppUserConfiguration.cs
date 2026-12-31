using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Security.AppUser</c> (entidad <see cref="AppUser"/>).
/// </summary>
public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("AppUser", "Security");
        builder.Property(x => x.Email).HasMaxLength(254).IsRequired();
        builder.Property(x => x.Names).HasMaxLength(80).IsRequired();
        builder.Property(x => x.PaternalSurname).HasMaxLength(80).IsRequired();
        builder.Property(x => x.MaternalSurname).HasMaxLength(80).IsRequired();
        builder.Ignore(x => x.FullName);
        builder.Property(x => x.Phone).Ascii(20);
        builder.Property(x => x.LanguageCode).Ascii(10).IsRequired().HasDefaultValue("es-PE");
        builder.Property(x => x.PasswordHash).Ascii(200).IsRequired();
        builder.Property(x => x.EmailConfirmationTokenHash).Ascii(64);
        builder.Property(x => x.PasswordRecoveryTokenHash).Ascii(64);
        builder.Property(x => x.ProtectedTotpSecret).Ascii(1000);
        builder.Property(x => x.ProtectedPendingTotpSecret).Ascii(1000);
        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => x.EmailConfirmationTokenHash).IsUnique().HasFilter("[EmailConfirmationTokenHash] IS NOT NULL");
        builder.HasIndex(x => x.PasswordRecoveryTokenHash).IsUnique().HasFilter("[PasswordRecoveryTokenHash] IS NOT NULL");
        builder.HasIndex(x => x.PublicId).IsUnique();
    }
}