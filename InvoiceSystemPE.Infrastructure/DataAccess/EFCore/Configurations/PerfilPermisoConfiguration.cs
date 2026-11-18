using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class PerfilPermisoConfiguration : IEntityTypeConfiguration<PerfilPermiso>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<PerfilPermiso> builder)
    {
        builder.ToTable("PerfilPermiso");
        builder.Property(x => x.Permiso).Ascii(50).IsRequired();
        // Los permisos son parte del perfil: se borran con él.
        builder.HasOne(x => x.Perfil).WithMany(x => x.Permisos).HasForeignKey(x => x.PerfilId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.PerfilId, x.Permiso }).IsUnique();
    }
}