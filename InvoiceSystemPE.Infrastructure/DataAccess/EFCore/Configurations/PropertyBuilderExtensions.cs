using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

internal static class PropertyBuilderExtensions
{
    /// <summary>
    /// Código SUNAT de longitud fija: char(n).
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    /// <param name="length">Valor de entrada 'length'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static PropertyBuilder<string> FixedCode(this PropertyBuilder<string> builder, int length)
    {
        return builder.HasMaxLength(length).IsFixedLength().IsUnicode(false).IsRequired();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    /// <param name="length">Valor de entrada 'length'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static PropertyBuilder<string> OptionalFixedCode(this PropertyBuilder<string> builder, int length)
    {
        return builder.HasMaxLength(length).IsFixedLength().IsUnicode(false);
    }

    /// <summary>
    /// Texto sin acentos (códigos, hashes, rutas): varchar(n).
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    /// <param name="length">Valor de entrada 'length'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static PropertyBuilder<T> Ascii<T>(this PropertyBuilder<T> builder, int length)
    {
        return builder.HasMaxLength(length).IsUnicode(false);
    }

    /// <summary>
    /// Cantidades y valores unitarios: SUNAT admite hasta 10 decimales.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static PropertyBuilder<decimal> Unit(this PropertyBuilder<decimal> builder)
    {
        return builder.HasPrecision(18, 10);
    }
}