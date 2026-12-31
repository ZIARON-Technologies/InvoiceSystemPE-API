using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuario");
        builder.Property(x => x.Correo).HasMaxLength(254).IsRequired();
        builder.Property(x => x.Nombres).HasMaxLength(80).IsRequired();
        builder.Property(x => x.ApellidoPaterno).HasMaxLength(80).IsRequired();
        builder.Property(x => x.ApellidoMaterno).HasMaxLength(80).IsRequired();
        builder.Ignore(x => x.NombreCompleto);
        builder.Property(x => x.Telefono).Ascii(20);
        builder.Property(x => x.PasswordHash).Ascii(200).IsRequired();
        builder.Property(x => x.HashTokenConfirmacionCorreo).Ascii(64);
        builder.Property(x => x.HashTokenRecuperacionClave).Ascii(64);
        builder.Property(x => x.SecretoTotpProtegido).Ascii(1000);
        builder.Property(x => x.SecretoTotpPendienteProtegido).Ascii(1000);
        builder.HasIndex(x => x.Correo).IsUnique();
        builder.HasIndex(x => x.HashTokenConfirmacionCorreo).IsUnique().HasFilter("[HashTokenConfirmacionCorreo] IS NOT NULL");
        builder.HasIndex(x => x.HashTokenRecuperacionClave).IsUnique().HasFilter("[HashTokenRecuperacionClave] IS NOT NULL");
        builder.HasIndex(x => x.IdPublico).IsUnique();
    }
}