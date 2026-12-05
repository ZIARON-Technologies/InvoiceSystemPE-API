using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Persistencia de la GRE, aislada por empresa y con numeración única por tipo y serie.
/// </summary>
public class GuiaRemisionConfiguration : IEntityTypeConfiguration<GuiaRemision>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<GuiaRemision> builder)
    {
        builder.ToTable("GuiaRemision");
        builder.Property(x => x.Serie).CodigoFijo(4);
        builder.Property(x => x.MotivoTraslado).CodigoFijo(2);
        builder.Property(x => x.DescripcionMotivo).Ascii(100);
        builder.Property(x => x.Observaciones).Ascii(250);
        builder.Property(x => x.ModalidadTransporte).CodigoFijo(2);
        builder.Property(x => x.DestinatarioTipoDocumento).CodigoFijo(1);
        builder.Property(x => x.DestinatarioNumeroDocumento).Ascii(20).IsRequired();
        builder.Property(x => x.DestinatarioNombre).Ascii(300).IsRequired();
        builder.Property(x => x.DireccionPartida).Ascii(500).IsRequired();
        builder.Property(x => x.UbigeoPartida).CodigoFijo(6);
        builder.Property(x => x.DireccionLlegada).Ascii(500).IsRequired();
        builder.Property(x => x.UbigeoLlegada).CodigoFijo(6);
        builder.Property(x => x.TransportistaRuc).Ascii(11);
        builder.Property(x => x.TransportistaRazonSocial).Ascii(300);
        builder.Property(x => x.TransportistaRegistroMtc).Ascii(20);
        builder.Property(x => x.ProveedorTipoDocumento).CodigoFijoOpcional(1);
        builder.Property(x => x.ProveedorNumeroDocumento).Ascii(20);
        builder.Property(x => x.ProveedorNombre).Ascii(300);
        builder.Property(x => x.CompradorTipoDocumento).CodigoFijoOpcional(1);
        builder.Property(x => x.CompradorNumeroDocumento).Ascii(20);
        builder.Property(x => x.CompradorNombre).Ascii(300);
        builder.Property(x => x.RemitenteTipoDocumento).CodigoFijoOpcional(1);
        builder.Property(x => x.RemitenteNumeroDocumento).Ascii(20);
        builder.Property(x => x.RemitenteNombre).Ascii(300);
        builder.Property(x => x.PagadorFlete).Ascii(15);
        builder.Property(x => x.PagadorTipoDocumento).CodigoFijoOpcional(1);
        builder.Property(x => x.PagadorNumeroDocumento).Ascii(20);
        builder.Property(x => x.PagadorNombre).Ascii(300);
        builder.Property(x => x.CodigoEstablecimientoPartida).CodigoFijoOpcional(4);
        builder.Property(x => x.CodigoEstablecimientoLlegada).CodigoFijoOpcional(4);
        builder.Property(x => x.VehiculoPlaca).Ascii(10);
        builder.Property(x => x.ConductorTipoDocumento).CodigoFijoOpcional(1);
        builder.Property(x => x.ConductorNumeroDocumento).Ascii(20);
        builder.Property(x => x.ConductorNombres).Ascii(250);
        builder.Property(x => x.ConductorApellidos).Ascii(250);
        builder.Property(x => x.ConductorLicencia).Ascii(30);
        builder.Property(x => x.PesoBruto).HasPrecision(18, 3);
        builder.Property(x => x.UnidadPeso).CodigoFijo(3).IsRequired();
        builder.Property(x => x.CodigoHash).Ascii(200);
        builder.Property(x => x.RutaXml).Ascii(500);
        builder.Property(x => x.RutaCdr).Ascii(500);
        builder.Property(x => x.RutaPdf).Ascii(500);
        builder.Property(x => x.SunatCodigo).Ascii(20);
        builder.Property(x => x.SunatMensaje).Ascii(1000);
        builder.Property(x => x.TicketSunat).Ascii(50);
        builder.Property(x => x.ClaveIdempotencia).Ascii(80);
        builder.Property(x => x.HuellaIdempotencia).Ascii(64);
        builder.Property(x => x.EnlaceQr).Ascii(500);
        builder.Property(x => x.RowVersion).IsRowVersion().IsRequired();
        builder.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId);
        builder.HasIndex(x => x.IdPublico).IsUnique();
        builder.HasIndex(x => new { x.EmpresaId, x.Tipo, x.Serie, x.Numero }).IsUnique();
        builder.HasIndex(x => new { x.EmpresaId, x.ClaveIdempotencia }).IsUnique().HasFilter("[ClaveIdempotencia] IS NOT NULL");
    }
}