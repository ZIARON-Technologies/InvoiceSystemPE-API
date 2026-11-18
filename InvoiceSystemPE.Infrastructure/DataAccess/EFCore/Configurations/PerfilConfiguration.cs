using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class PerfilConfiguration : IEntityTypeConfiguration<Perfil>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Perfil> builder)
    {
        builder.ToTable("Perfil");
        builder.Property(x => x.Nombre).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Descripcion).HasMaxLength(200);
        builder.HasOne(x => x.Cuenta).WithMany(x => x.Perfiles).HasForeignKey(x => x.CuentaId);
        builder.HasIndex(x => new { x.CuentaId, x.Nombre }).IsUnique();
        builder.HasIndex(x => x.IdPublico).IsUnique();
    }
}