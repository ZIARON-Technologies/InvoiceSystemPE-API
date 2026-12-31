using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Security.RefreshToken</c> (entidad <see cref="RefreshToken"/>).
/// </summary>
public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshToken", "Security");
        builder.Property(x => x.HashToken).Ascii(64).IsFixedLength().IsRequired();
        builder.Property(x => x.Ip).Ascii(45);
        builder.Property(x => x.Browser).HasMaxLength(300);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
        builder.HasIndex(x => x.HashToken).IsUnique();
        builder.Property(x => x.RevocationReason).HasConversion<byte>();
        builder.HasIndex(x => new { x.UserId, x.RevokedAt });
        // Se consulta en cada petición (sesión única): ¿sigue vigente la sesión del token de acceso?
        builder.HasIndex(x => new { x.Session, x.RevokedAt });
    }
}