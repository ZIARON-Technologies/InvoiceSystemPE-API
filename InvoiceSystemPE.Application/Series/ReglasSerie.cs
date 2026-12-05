using InvoiceSystemPE.Common.Catalogs;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Application.Series;

/// <summary>
/// Qué series se pueden crear. Formato de SUNAT (Manual del programador y reglas de validación): 4 caracteres; la
/// factura y sus notas empiezan con F, la boleta y sus notas con B, la guía de remisión remitente con T y la
/// transportista con V. Las series que empiezan con un número son de contingencia (comprobantes físicos) y no se usan
/// aquí.
/// </summary>
public static partial class ReglasSerie
{
    /// <summary>
    /// Número más alto que admite SUNAT (8 dígitos).
    /// </summary>
    public const int NumeroMaximo = 99_999_999;

    /// <summary>
    /// Tipos de documento con serie (catálogo 01) y su nombre para la pantalla. Cada comprobante que emite el sistema es
    /// electrónico ("Factura electrónica", "Boleta de venta electrónica" en las Reglas de validación de SUNAT; la
    /// boleta se abrevia "Boleta electrónica"). El catálogo 01 guarda la descripción oficial corta ("Factura").
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> TiposDocumento = new Dictionary<string, string>
    {
        [TipoDocumento.Factura] = "Factura electrónica",
        [TipoDocumento.Boleta] = "Boleta electrónica",
        [TipoDocumento.NotaCredito] = "Nota de crédito electrónica",
        [TipoDocumento.NotaDebito] = "Nota de débito electrónica",
        [TipoDocumento.GuiaRemisionRemitente] = "Guía de remisión remitente electrónica",
        [TipoDocumento.GuiaRemisionTransportista] = "Guía de remisión transportista electrónica"
    };

    /// <summary>
    /// Código limpio (sin espacios, en mayúsculas) y el error si no cumple el formato del tipo.
    /// </summary>
    /// <param name="tipoDocumento">Tipo de documento ya validado.</param>
    /// <param name="codigo">Código escrito por el usuario.</param>
    /// <returns>El resultado de la operación.</returns>
    public static (string Codigo, string Error) ValidarCodigo(string tipoDocumento, string codigo)
    {
        var limpio = (codigo ?? string.Empty).Trim().ToUpperInvariant();
        if (tipoDocumento is TipoDocumento.GuiaRemisionRemitente or TipoDocumento.GuiaRemisionTransportista)
        {
            var esRemitente = tipoDocumento == TipoDocumento.GuiaRemisionRemitente;
            var letra = esRemitente ? 'T' : 'V';
            var nombre = esRemitente ? "guía de remisión remitente" : "guía de remisión transportista";
            if (FormatoGuia().IsMatch(limpio) && limpio[0] == letra)
            {
                return (limpio, null);
            }

            return (limpio, $"La serie de una {nombre} tiene 4 caracteres y empieza con {letra}. Ejemplo: {letra}001.");
        }

        if (!Formato().IsMatch(limpio))
        {
            return (limpio, "La serie tiene 4 caracteres: una letra F o B y 3 letras o números. Ejemplo: F001.");
        }

        var error = tipoDocumento switch
        {
            TipoDocumento.Factura when limpio[0] != 'F' => "La serie de una factura empieza con F. Ejemplo: F001.",
            TipoDocumento.Boleta when limpio[0] != 'B' => "La serie de una boleta empieza con B. Ejemplo: B001.",
            TipoDocumento.NotaCredito or TipoDocumento.NotaDebito when limpio[0] is not ('F' or 'B') => "La serie de una nota empieza con F o B, según el documento que modifica. Ejemplo: F001.",
            _ => null
        };

        return (limpio, error);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^[FB][A-Z0-9]{3}$")]
    private static partial Regex Formato();

    /// <summary>
    /// Formato de la serie de una guía de remisión electrónica (T### o V###).
    /// </summary>
    /// <returns>La expresión regular.</returns>
    [GeneratedRegex("^[TV][A-Z0-9]{3}$")]
    private static partial Regex FormatoGuia();
}