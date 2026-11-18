using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class EmpresaCredencialConfiguration : IEntityTypeConfiguration<EmpresaCredencial>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<EmpresaCredencial> builder)
    {
        builder.ToTable("EmpresaCredencial");
        builder.Property(x => x.UsuarioSol).Ascii(20);
        builder.Property(x => x.SecretoClaveSol).Ascii(150);
        builder.Property(x => x.SecretoCertificado).Ascii(150);
        builder.Property(x => x.CertificadoTitular).HasMaxLength(200);
        builder.Property(x => x.OseUrl).HasMaxLength(300);
        builder.HasOne(x => x.Empresa).WithOne(x => x.Credencial).HasForeignKey<EmpresaCredencial>(x => x.EmpresaId);
        builder.HasIndex(x => x.EmpresaId).IsUnique();
    }
}