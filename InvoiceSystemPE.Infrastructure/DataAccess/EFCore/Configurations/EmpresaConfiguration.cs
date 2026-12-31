using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class EmpresaConfiguration : IEntityTypeConfiguration<Empresa>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Empresa> builder)
    {
        builder.ToTable("Empresa");
        builder.Property(x => x.Ruc).CodigoFijo(11);
        builder.Property(x => x.RazonSocial).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NombreComercial).HasMaxLength(200);
        builder.Property(x => x.Direccion).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Urbanizacion).HasMaxLength(100);
        builder.Property(x => x.Departamento).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Provincia).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Distrito).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Ubigeo).CodigoFijo(6);
        builder.Property(x => x.CodigoEstablecimiento).CodigoFijo(4);
        builder.Property(x => x.CuentaDetracciones).Ascii(30);
        builder.Property(x => x.Correo).HasMaxLength(254);
        builder.Property(x => x.Telefono).Ascii(20);
        builder.Property(x => x.SitioWeb).HasMaxLength(200);
        builder.Property(x => x.LogoRuta).HasMaxLength(300);
        builder.HasOne(x => x.Cuenta).WithMany(x => x.Empresas).HasForeignKey(x => x.CuentaId);
        builder.HasIndex(x => new { x.CuentaId, x.Ruc }).IsUnique();
        builder.HasIndex(x => x.IdPublico).IsUnique();
    }
}