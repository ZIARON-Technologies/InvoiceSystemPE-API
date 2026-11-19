using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Tabla <c>CodigoVerificacion</c>: solo hash, vencimiento e intentos de cada código.</summary>
public class CodigoVerificacionConfiguration : IEntityTypeConfiguration<CodigoVerificacion>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CodigoVerificacion> builder)
    {
        builder.ToTable("CodigoVerificacion");
        builder.Property(x => x.Proposito).HasConversion<byte>();
        builder.Property(x => x.HashCodigo).Ascii(200).IsRequired();
        builder.HasIndex(x => new { x.UsuarioId, x.Proposito, x.Expira });
        builder.HasOne(x => x.Usuario).WithMany(x => x.CodigosVerificacion).HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
    }
}