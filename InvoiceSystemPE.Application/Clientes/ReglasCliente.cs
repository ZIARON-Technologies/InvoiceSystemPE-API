using InvoiceSystemPE.Common;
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

    /// <summary>Identifica la regla incumplida para el número de documento.</summary>
    /// <param name="mensaje">Mensaje de validación.</param>
    /// <returns>Código estable de la regla reconocida.</returns>
    public static string CodigoError(string mensaje)
    {
        return mensaje switch
        {
            AppResponseMessages.CustomerValidation.InvalidRuc => AppResponseCodes.Messages.CustomerValidation.InvalidRuc,
            AppResponseMessages.CustomerValidation.RucLength => AppResponseCodes.Messages.CustomerValidation.RucLength,
            AppResponseMessages.CustomerValidation.DniLength => AppResponseCodes.Messages.CustomerValidation.DniLength,
            AppResponseMessages.CustomerValidation.DocumentCharacters => AppResponseCodes.Messages.CustomerValidation.DocumentCharacters,
            _ => null
        };
    }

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
                limpio.Length == 11 ? AppResponseMessages.CustomerValidation.InvalidRuc : AppResponseMessages.CustomerValidation.RucLength,
            TipoDocumentoIdentidad.Dni when limpio.Length != 8 || !limpio.All(char.IsAsciiDigit) => AppResponseMessages.CustomerValidation.DniLength,
            TipoDocumentoIdentidad.CarnetExtranjeria or TipoDocumentoIdentidad.Pasaporte
                when limpio.Length is 0 or > 12 || !limpio.All(char.IsAsciiLetterOrDigit) => AppResponseMessages.CustomerValidation.DocumentCharacters,
            _ => null
        };

        return (limpio, error);
    }
}