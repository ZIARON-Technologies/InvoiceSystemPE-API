using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Validacion;

namespace InvoiceSystemPE.Application.Clientes;

/// <summary>
/// Tipos de documento que se aceptan para un cliente (catálogo N.° 06) y su formato.
/// </summary>
public static class ReglasCliente
{
    /// <summary>
    /// Código del catálogo 06 → nombre para la pantalla.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> TiposDocumento = new Dictionary<string, string>
    {
        [TipoDocumentoIdentidad.Ruc] = "RUC",
        [TipoDocumentoIdentidad.Dni] = "DNI",
        [TipoDocumentoIdentidad.CarnetExtranjeria] = "Carné de extranjería",
        [TipoDocumentoIdentidad.Pasaporte] = "Pasaporte"
    };

    /// <summary>
    /// Número limpio (sin espacios, en mayúsculas) y el error si no cumple el formato del tipo.
    /// </summary>
    /// <param name="tipo">Valor de entrada 'tipo'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static (string Numero, string Error) ValidarDocumento(string tipo, string numero)
    {
        var limpio = string.Concat((numero ?? string.Empty).Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
        string error = tipo switch
        {
            TipoDocumentoIdentidad.Ruc when !Ruc.EsValido(limpio) =>
                limpio.Length == 11 ? "El RUC no es válido: revisa los dígitos." : "El RUC debe tener 11 dígitos.",
            TipoDocumentoIdentidad.Dni when limpio.Length != 8 || !limpio.All(char.IsAsciiDigit) => "El DNI debe tener 8 dígitos.",
            TipoDocumentoIdentidad.CarnetExtranjeria or TipoDocumentoIdentidad.Pasaporte
                when limpio.Length is 0 or > 12 || !limpio.All(char.IsAsciiLetterOrDigit) => "Escribe hasta 12 letras o números.",
            _ => null
        };

        return (limpio, error);
    }
}