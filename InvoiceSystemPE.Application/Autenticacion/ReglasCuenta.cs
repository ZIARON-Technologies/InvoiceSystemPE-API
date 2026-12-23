using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using System.Net.Mail;

namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>
/// Reglas para registrar e iniciar sesión. El frontend muestra las mismas reglas al escribir.
/// </summary>
public static class ReglasCuenta
{

    /// <summary>
    /// Define el valor constante ClaveMinimo.
    /// </summary>
    public const int ClaveMinimo = 8;

    /// <summary>
    /// Define el valor constante ClaveMaximo.
    /// </summary>
    public const int ClaveMaximo = 100;

    /// <summary>
    /// Define el valor constante NombreMaximo.
    /// </summary>
    public const int NombreMaximo = 80;

    /// <summary>
    /// Define el valor constante CorreoMaximo.
    /// </summary>
    public const int CorreoMaximo = 254;

    /// <summary>
    /// Correo en minúsculas y sin espacios: es el usuario de inicio de sesión.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string NormalizarCorreo(string correo)
    {
        return (correo ?? string.Empty).Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsCorreoValido(string correo)
    {
        if (correo.Length is 0 or > CorreoMaximo || correo.Contains(' ', StringComparison.Ordinal))
        {
            return false;
        }

        return MailAddress.TryCreate(correo, out var direccion)
            && direccion.Address == correo
            && direccion.Host.Contains('.', StringComparison.Ordinal);
    }

    /// <summary>
    /// Mínimo 8 caracteres, con al menos una letra y un número. Devuelve el mensaje de error o null.
    /// </summary>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string ValidarClave(string clave)
    {
        return ValidarClaveConCodigo(clave).Mensaje;
    }

    /// <summary>Valida la contraseña y devuelve el código estable asociado a cada regla.</summary>
    /// <param name="clave">Contraseña que se validará.</param>
    /// <returns>Mensaje y código de la primera regla incumplida, o valores nulos.</returns>
    public static (string Mensaje, string Codigo) ValidarClaveConCodigo(string clave)
    {
        if (string.IsNullOrEmpty(clave) || clave.Length < ClaveMinimo)
        {
            return (AppResponseMessages.Password.MinimumLength(ClaveMinimo), AppResponseCodes.Messages.Password.MinimumLength);
        }

        if (clave.Length > ClaveMaximo)
        {
            return (AppResponseMessages.Password.MaximumLength(ClaveMaximo), AppResponseCodes.Messages.Password.MaximumLength);
        }

        if (!clave.Any(char.IsLetter) || !clave.Any(char.IsDigit))
        {
            return (AppResponseMessages.Password.RequiresLettersAndNumbers, AppResponseCodes.Messages.Password.RequiresLettersAndNumbers);
        }

        return (null, null);
    }

    /// <summary>
    /// Valida los datos del registro. Las claves del diccionario son los nombres de los campos (camelCase).
    /// </summary>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ValidationErrors ValidarRegistro(SolicitudRegistro solicitud, string correo)
    {
        var errores = new ValidationErrors();
        ValidarNombre(errores, "nombres", solicitud.Nombres, AppResponseMessages.ValidationFragments.YourNames);
        ValidarApellidos(errores, solicitud.ApellidoPaterno, solicitud.ApellidoMaterno, AppResponseMessages.ValidationFragments.YourPossessive);

        if (!EsCorreoValido(correo))
        {
            errores.AddError("correo", AppResponseMessages.BusinessErrors.Validation003, AppResponseCodes.Messages.BusinessErrors.Validation003);
        }

        var (Mensaje, Codigo) = ValidarClaveConCodigo(solicitud.Clave);
        if (Mensaje is { } errorClave)
        {
            errores.AddError("clave", errorClave, Codigo);
        }

        return errores;
    }

    /// <summary>
    /// Apellido paterno y materno, los dos obligatorios. Los errores van en <c>apellidoPaterno</c> y
    /// <c>apellidoMaterno</c>.
    /// </summary>
    /// <param name="errores">Errores por campo donde se agregan los que se encuentren.</param>
    /// <param name="paterno">Apellido paterno recibido.</param>
    /// <param name="materno">Apellido materno recibido.</param>
    /// <param name="posesivo">"tu" cuando lo escribe la propia persona; "su" cuando lo escribe otra.</param>
    public static void ValidarApellidos(Dictionary<string, string> errores, string paterno, string materno, string posesivo)
    {
        ValidarNombre(errores, "apellidoPaterno", paterno, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.ValidationFragments.PaternalSurname, posesivo));
        ValidarNombre(errores, "apellidoMaterno", materno, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.ValidationFragments.MaternalSurname, posesivo));
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <param name="campo">Valor de entrada 'campo'.</param>
    /// <param name="valor">Valor de entrada 'valor'.</param>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    private static void ValidarNombre(Dictionary<string, string> errores, string campo, string valor, string texto)
    {
        var limpio = valor?.Trim() ?? string.Empty;
        if (limpio.Length == 0)
        {
            AgregarError(errores, campo, AppResponseMessages.Dynamic.EnterValue(texto), AppResponseCodes.Messages.Dynamic.EnterValue);
        }
        else
        {
            if (limpio.Length > NombreMaximo)
            {
                AgregarError(errores, campo, AppResponseMessages.Dynamic.MaximumCharacters(NombreMaximo), AppResponseCodes.Messages.Dynamic.MaximumCharacters);
            }
        }
    }
    /// <summary>Agrega un error manteniendo su código cuando el destino lo admite.</summary>
    private static void AgregarError(Dictionary<string, string> errores, string campo, string mensaje, string codigo)
    {
        if (errores is ValidationErrors trazables)
        {
            trazables.AddError(campo, mensaje, codigo);
        }
        else
        {
            errores[campo] = mensaje;
        }
    }
}