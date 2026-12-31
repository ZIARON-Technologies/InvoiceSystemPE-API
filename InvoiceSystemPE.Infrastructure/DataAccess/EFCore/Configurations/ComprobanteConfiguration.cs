using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

public class ComprobanteConfiguration : IEntityTypeConfiguration<Comprobante>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<Comprobante> builder)
    {
        builder.ToTable("Comprobante");
        builder.Property(x => x.TipoDocumento).CodigoFijo(2);
        builder.Property(x => x.Serie).CodigoFijo(4);
        builder.Property(x => x.Moneda).CodigoFijo(3);
        builder.Property(x => x.TipoCambio).HasPrecision(9, 3);
        builder.Property(x => x.TipoOperacion).CodigoFijo(4);

        builder.Property(x => x.ClienteTipoDocumento).Ascii(1).IsFixedLength().IsRequired();
        builder.Property(x => x.ClienteNumeroDocumento).Ascii(15).IsRequired();
        builder.Property(x => x.ClienteNombre).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ClienteDireccion).HasMaxLength(250);
        builder.Property(x => x.ClienteCorreo).HasMaxLength(254);

        builder.Property(x => x.PorcentajeIgv).HasPrecision(5, 2);
        builder.Property(x => x.MontoEnLetras).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Observaciones).HasMaxLength(500);
        builder.Property(x => x.TotalPrecioVenta).HasPrecision(18, 2);
        builder.Property(x => x.TotalAnticipos).HasPrecision(18, 2);
        builder.Property(x => x.AnticiposGravado).HasPrecision(18, 2);
        builder.Property(x => x.AnticiposExonerado).HasPrecision(18, 2);
        builder.Property(x => x.AnticiposInafecto).HasPrecision(18, 2);
        builder.Property(x => x.DetraccionCodigo).CodigoFijoOpcional(3);
        builder.Property(x => x.DetraccionPorcentaje).HasPrecision(6, 3);
        builder.Property(x => x.DetraccionMonto).HasPrecision(18, 2);
        builder.Property(x => x.DetraccionCuenta).Ascii(30);
        builder.Property(x => x.DetraccionMedioPago).CodigoFijoOpcional(3);
        builder.Property(x => x.PercepcionCodigo).CodigoFijoOpcional(2);
        builder.Property(x => x.PercepcionPorcentaje).HasPrecision(6, 3);
        builder.Property(x => x.PercepcionBase).HasPrecision(18, 2);
        builder.Property(x => x.PercepcionMonto).HasPrecision(18, 2);
        builder.Property(x => x.PercepcionTotal).HasPrecision(18, 2);
        builder.Property(x => x.RetencionPorcentaje).HasPrecision(6, 3);
        builder.Property(x => x.RetencionBase).HasPrecision(18, 2);
        builder.Property(x => x.RetencionMonto).HasPrecision(18, 2);

        builder.Property(x => x.DocModificadoTipo).CodigoFijoOpcional(2);
        builder.Property(x => x.DocModificadoSerie).CodigoFijoOpcional(4);
        builder.Property(x => x.MotivoCodigo).CodigoFijoOpcional(2);
        builder.Property(x => x.MotivoDescripcion).HasMaxLength(500);

        builder.Property(x => x.CodigoHash).Ascii(100);
        builder.Property(x => x.RutaXml).HasMaxLength(300);
        builder.Property(x => x.RutaCdr).HasMaxLength(300);
        builder.Property(x => x.RutaPdf).HasMaxLength(300);
        builder.Property(x => x.SunatCodigo).Ascii(10);
        builder.Property(x => x.SunatMensaje).HasMaxLength(1000);
        builder.Property(x => x.ClaveIdempotencia).Ascii(80);
        builder.Property(x => x.HuellaIdempotencia).Ascii(64);
        builder.Property(x => x.RowVersion).IsRowVersion().IsRequired();

        builder.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId);
        builder.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId);
        builder.HasOne(x => x.DocumentoModificado).WithMany().HasForeignKey(x => x.DocumentoModificadoId);
        builder.HasOne(x => x.ApiKey).WithMany().HasForeignKey(x => x.ApiKeyId);

        builder.HasIndex(x => new { x.EmpresaId, x.TipoDocumento, x.Serie, x.Numero }).IsUnique();
        builder.HasIndex(x => new { x.EmpresaId, x.FechaEmision });
        builder.HasIndex(x => new { x.EmpresaId, x.Estado });
        // Para el Worker: comprobantes por enviar o reintentar.
        builder.HasIndex(x => new { x.Estado, x.ProximoIntento });
        builder.HasIndex(x => new { x.EmpresaId, x.ClaveIdempotencia }).IsUnique().HasFilter("[ClaveIdempotencia] IS NOT NULL");
        builder.HasIndex(x => x.IdPublico).IsUnique();
    }
}