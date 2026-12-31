using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Tabla <c>PasswordHistory</c>: hash de las contraseñas que cada usuario ya usó.</summary>
public class PasswordHistoryConfiguration : IEntityTypeConfiguration<PasswordHistory>
{
    /// <summary>Define columnas, índice por usuario y fecha, y el borrado en cascada con el usuario.</summary>
    /// <param name="builder">Constructor de la entidad.</param>
    public void Configure(EntityTypeBuilder<PasswordHistory> builder)
    {
        builder.ToTable("PasswordHistory", "Security");
        builder.Property(x => x.PasswordHash).Ascii(200).IsRequired();
        builder.HasIndex(x => new { x.UserId, x.ReplacedAt });
        builder.HasOne(x => x.User).WithMany(x => x.PreviousPasswords).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}