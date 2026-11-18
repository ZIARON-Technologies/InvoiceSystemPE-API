using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

internal static class PropertyBuilderExtensions
{
    /// <summary>
    /// Código SUNAT de longitud fija: char(n).
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    /// <param name="longitud">Valor de entrada 'longitud'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static PropertyBuilder<string> CodigoFijo(this PropertyBuilder<string> builder, int longitud)
    {
        return builder.HasMaxLength(longitud).IsFixedLength().IsUnicode(false).IsRequired();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    /// <param name="longitud">Valor de entrada 'longitud'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static PropertyBuilder<string> CodigoFijoOpcional(this PropertyBuilder<string> builder, int longitud)
    {
        return builder.HasMaxLength(longitud).IsFixedLength().IsUnicode(false);
    }

    /// <summary>
    /// Texto sin acentos (códigos, hashes, rutas): varchar(n).
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    /// <param name="longitud">Valor de entrada 'longitud'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static PropertyBuilder<T> Ascii<T>(this PropertyBuilder<T> builder, int longitud)
    {
        return builder.HasMaxLength(longitud).IsUnicode(false);
    }

    /// <summary>
    /// Cantidades y valores unitarios: SUNAT admite hasta 10 decimales.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static PropertyBuilder<decimal> Unitario(this PropertyBuilder<decimal> builder)
    {
        return builder.HasPrecision(18, 10);
    }
}