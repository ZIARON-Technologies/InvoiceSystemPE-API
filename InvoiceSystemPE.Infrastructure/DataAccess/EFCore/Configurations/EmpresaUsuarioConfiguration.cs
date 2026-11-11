using InvoiceSystemPE.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class EmpresaUsuarioConfiguration : IEntityTypeConfiguration<EmpresaUsuarioEntity>
{
    public void Configure(EntityTypeBuilder<EmpresaUsuarioEntity> builder)
    {
        builder.ToTable("EmpresaUsuario");
        builder.HasOne(x => x.Empresa).WithMany(x => x.Usuarios).HasForeignKey(x => x.EmpresaId);
        builder.HasOne(x => x.Usuario).WithMany(x => x.Empresas).HasForeignKey(x => x.UsuarioId);
        builder.HasIndex(x => new { x.EmpresaId, x.UsuarioId }).IsUnique();
        builder.HasIndex(x => x.UsuarioId);
    }
}
