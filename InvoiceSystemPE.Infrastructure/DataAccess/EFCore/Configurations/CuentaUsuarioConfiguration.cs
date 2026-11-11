using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class CuentaUsuarioConfiguration : IEntityTypeConfiguration<CuentaUsuario>
{
    public void Configure(EntityTypeBuilder<CuentaUsuario> builder)
    {
        builder.ToTable("CuentaUsuario");
        builder.HasOne(x => x.Cuenta).WithMany(x => x.Usuarios).HasForeignKey(x => x.CuentaId);
        builder.HasOne(x => x.Usuario).WithMany(x => x.Cuentas).HasForeignKey(x => x.UsuarioId);
        builder.HasIndex(x => new { x.CuentaId, x.UsuarioId }).IsUnique();
    }
}