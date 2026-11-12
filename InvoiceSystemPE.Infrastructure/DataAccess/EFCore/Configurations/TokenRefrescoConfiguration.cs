using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class TokenRefrescoConfiguration : IEntityTypeConfiguration<TokenRefresco>
{
    public void Configure(EntityTypeBuilder<TokenRefresco> builder)
    {
        builder.ToTable("TokenRefresco");
        builder.Property(x => x.HashToken).Ascii(64).IsFixedLength().IsRequired();
        builder.Property(x => x.Ip).Ascii(45);
        builder.Property(x => x.Navegador).HasMaxLength(300);
        builder.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        builder.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId);
        builder.HasIndex(x => x.HashToken).IsUnique();
        builder.HasIndex(x => new { x.UsuarioId, x.RevocadoEl });
    }
}