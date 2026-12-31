using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de las asignaciones operativas de plataforma.</summary>
public sealed class PermisoPlataformaUsuarioConfiguration : IEntityTypeConfiguration<PermisoPlataformaUsuario>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PermisoPlataformaUsuario> builder)
    {
        builder.ToTable("PermisoPlataformaUsuario");
        builder.Property(x => x.Codigo).HasMaxLength(100).IsRequired();
        builder.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.UsuarioId, x.Codigo }).IsUnique();
    }
}