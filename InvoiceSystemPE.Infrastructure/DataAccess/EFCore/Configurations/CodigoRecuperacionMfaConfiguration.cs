using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Persistencia de códigos de recuperación MFA sin el valor original.</summary>
public class CodigoRecuperacionMfaConfiguration : IEntityTypeConfiguration<CodigoRecuperacionMfa>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CodigoRecuperacionMfa> builder)
    {
        builder.ToTable("CodigoRecuperacionMfa");
        builder.Property(x => x.HashCodigo).Ascii(64).IsRequired();
        builder.HasIndex(x => x.HashCodigo).IsUnique();
        builder.HasOne(x => x.Usuario).WithMany(x => x.CodigosRecuperacionMfa).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
    }
}