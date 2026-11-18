using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class EmpresaUsuarioConfiguration : IEntityTypeConfiguration<EmpresaUsuario>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<EmpresaUsuario> builder)
    {
        builder.ToTable("EmpresaUsuario");
        builder.HasOne(x => x.Empresa).WithMany(x => x.Usuarios).HasForeignKey(x => x.EmpresaId);
        builder.HasOne(x => x.Usuario).WithMany(x => x.Empresas).HasForeignKey(x => x.UsuarioId);
        builder.HasOne(x => x.Perfil).WithMany().HasForeignKey(x => x.PerfilId);
        builder.HasIndex(x => new { x.EmpresaId, x.UsuarioId }).IsUnique();
        builder.HasIndex(x => x.UsuarioId);
    }
}