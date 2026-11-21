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
        if (string.IsNullOrEmpty(clave) || clave.Length < ClaveMinimo)
        {
            return $"La contraseña debe tener al menos {ClaveMinimo} caracteres.";
        }

        if (clave.Length > ClaveMaximo)
        {
            return $"La contraseña no puede tener más de {ClaveMaximo} caracteres.";
        }

        if (!clave.Any(char.IsLetter) || !clave.Any(char.IsDigit))
        {
            return "La contraseña debe tener al menos una letra y un número.";
        }

        return null;
    }

    /// <summary>
    /// Valida los datos del registro. Las claves del diccionario son los nombres de los campos (camelCase).
    /// </summary>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static Dictionary<string, string> ValidarRegistro(SolicitudRegistro solicitud, string correo)
    {
        var errores = new Dictionary<string, string>();
        ValidarNombre(errores, "nombres", solicitud.Nombres, "tus nombres");
        ValidarApellidos(errores, solicitud.ApellidoPaterno, solicitud.ApellidoMaterno, "tu");

        if (!EsCorreoValido(correo))
        {
            errores["correo"] = "Escribe un correo válido. Ejemplo: nombre@empresa.pe";
        }

        if (ValidarClave(solicitud.Clave) is { } errorClave)
        {
            errores["clave"] = errorClave;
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
        ValidarNombre(errores, "apellidoPaterno", paterno, $"{posesivo} apellido paterno");
        ValidarNombre(errores, "apellidoMaterno", materno, $"{posesivo} apellido materno");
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
            errores[campo] = $"Escribe {texto}.";
        }
        else
        {
            if (limpio.Length > NombreMaximo)
            {
                errores[campo] = $"Máximo {NombreMaximo} caracteres.";
            }
        }
    }
}