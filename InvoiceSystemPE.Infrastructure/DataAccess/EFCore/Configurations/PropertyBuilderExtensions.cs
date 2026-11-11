using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

internal static class PropertyBuilderExtensions
{
    /// <summary>Código SUNAT de longitud fija: char(n).</summary>
    public static PropertyBuilder<string> CodigoFijo(this PropertyBuilder<string> builder, int longitud) =>
        builder.HasMaxLength(longitud).IsFixedLength().IsUnicode(false).IsRequired();

    public static PropertyBuilder<string?> CodigoFijoOpcional(this PropertyBuilder<string?> builder, int longitud) =>
        builder.HasMaxLength(longitud).IsFixedLength().IsUnicode(false);

    /// <summary>Texto sin acentos (códigos, hashes, rutas): varchar(n).</summary>
    public static PropertyBuilder<T> Ascii<T>(this PropertyBuilder<T> builder, int longitud) =>
        builder.HasMaxLength(longitud).IsUnicode(false);

    /// <summary>Cantidades y valores unitarios: SUNAT admite hasta 10 decimales.</summary>
    public static PropertyBuilder<decimal> Unitario(this PropertyBuilder<decimal> builder) => builder.HasPrecision(18, 10);
}
