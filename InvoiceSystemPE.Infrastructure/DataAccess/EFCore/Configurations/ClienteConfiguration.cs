using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("Cliente");
        builder.Property(x => x.TipoDocumentoIdentidad).Ascii(1).IsFixedLength().IsRequired();
        builder.Property(x => x.NumeroDocumento).Ascii(15).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Direccion).HasMaxLength(250);
        builder.Property(x => x.Correo).HasMaxLength(254);
        builder.Property(x => x.Telefono).Ascii(20);
        builder.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId);
        builder.HasIndex(x => new { x.EmpresaId, x.TipoDocumentoIdentidad, x.NumeroDocumento }).IsUnique();
        builder.HasIndex(x => x.IdPublico).IsUnique();
    }
}