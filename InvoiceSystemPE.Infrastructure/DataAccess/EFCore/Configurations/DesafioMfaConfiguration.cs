using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Persistencia temporal de desafíos MFA previos a abrir una sesión.</summary>
public class DesafioMfaConfiguration : IEntityTypeConfiguration<DesafioMfa>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DesafioMfa> builder)
    {
        builder.ToTable("DesafioMfa");
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => new { x.UsuarioId, x.Expira });
        builder.HasOne(x => x.Usuario).WithMany(x => x.DesafiosMfa).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
    }
}